#!/usr/bin/env bash
# Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only
#
# Rehearsal of the server installation with the real Dictor on a throwaway Ubuntu machine (CI): the server scripts and app.conf out
# of the built archive, first setup of the owner through dictor-owner and the proxy, PDF preview by LibreOffice under the service's
# sandbox, upgrade to a second archive, backup, restore with the files and --rollback. It creates users, databases and services and
# removes nothing: never run it on a real server.
#
# Usage (as root): rehearsal.sh <folder with the archive of deploy/build-release.sh>

set -euo pipefail

[[ $EUID -eq 0 && "${CI:-}" == true ]] || { echo "Only as root on a CI machine (CI=true)." >&2; exit 1; }
built="$(cd "${1:?folder with the built archive}" && pwd)"
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
readonly built here
# Dictor refuses *.localhost as a public address; for *.local Caddy signs the certificate itself as well.
readonly host=dictor.local
work="$(mktemp -d /root/rehearsal.XXXXXX)"
readonly work

step() { echo; echo "######## $*"; }
fail() { echo "FAILED: $*" >&2; ss -ltnp >&2; journalctl -u dictor -u caddy --no-pager | grep -vE '^[[:space:]]|Stack trace|systemd-coredump' | tail -60 >&2
  journalctl -u dictor --no-pager -o cat | grep -vE '^[[:space:]]+(#[0-9]|Module |ELF )' | head -60 >&2; exit 1; }
expect() { [[ "$1" == "$2" ]] || fail "$3: expected '$2', got '$1'"; }
# The dump a backup names in its output. Never "the newest one there": another backup may lie beside it.
written() { sed -n 's/^Backup written: \(.*\.dump\.age\) and .*/\1/p' "$1" | grep . || fail "no backup is named in $1"; }
# The timers of an app stay on, as setup starts a stopped one again, but do not come due during this run: a backup of theirs holds the
# lock of the app, and an install or a restore beside it is refused.
timers_rest() { # <app>
  local timer
  for timer in "$1-backup.timer" "$1-connections.timer"; do
    [[ -e "/etc/systemd/system/$timer" ]] || continue
    mkdir -p "/etc/systemd/system/$timer.d"
    printf '[Timer]\nOnCalendar=\nOnCalendar=2099-01-01\n' > "/etc/systemd/system/$timer.d/rest.conf"
    systemctl daemon-reload
    systemctl restart "$timer"
    [[ "$(systemctl show -p NextElapseUSecRealtime --value "$timer")" == *2099-01-01* ]] || fail "$timer comes due during this run"
  done
}
owner() { python3 -I "$here/rehearsal_client.py" "$1" "https://$host" "$work/state.json" "${@:2}" || fail "the owner's step '$1'"; }
web() { curl -sk --max-time 10 -o "$work/body" -w '%{http_code}' "https://$host$1"; }
current() { basename "$(readlink -f /opt/dictor/current)"; }
sql() { (cd / && runuser -u postgres -- psql -X -v ON_ERROR_STOP=1 -tAq -d dictor -c "$1"); }

grep -q " $host\$" /etc/hosts || echo "127.0.0.1 $host" >> /etc/hosts

# The archive in a folder only root writes to, with the sum of the build run; the second release is the same build under another name.
first="$(basename "$built"/dictor-*.tar.gz .tar.gz)"
readonly first second="$first-second"
install -m 0644 "$built/$first.tar.gz" "$work/$first.tar.gz"
mkdir "$work/unpacked"
tar -xzf "$work/$first.tar.gz" -C "$work/unpacked"
mv "$work/unpacked/$first" "$work/unpacked/$second"
tar -C "$work/unpacked" -czf "$work/$second.tar.gz" "$second"
readonly deploy="$work/unpacked/$second/deploy"
sum() { sha256sum "$work/$1.tar.gz" | cut -d' ' -f1; }
expect "$(sum "$first")" "$(cut -d' ' -f1 "$built/$first.tar.gz.sha256")" "the archive's sum"
# The address an "outside" client of this machine uses.
own="$(ip -4 route get 1.1.1.1 | sed -n 's/.* src \([0-9.]*\).*/\1/p')"
[[ -n "$own" ]] || fail "no address of this machine beside loopback"
# Some runners have an egress proxy of their own on 127.0.0.2:443; the rehearsal's Caddy then takes its own addresses only.
if [[ -n "$(ss -Hltn src 127.0.0.2:443)" ]]; then
  mkdir -p /etc/caddy/sites
  sed 's|^{$|{\n\tdefault_bind 127.0.0.1 [::1] '"$own"'|' "$deploy/server/templates/Caddyfile.base" > /etc/caddy/Caddyfile
fi
# The runner's PostgreSQL is installed but stopped; setup asks for it to run before it looks for foreign databases.
systemctl start postgresql

step "setup from app.conf"
echo "listening before setup:"; ss -ltnp '( sport = :80 or sport = :443 )'
bash "$deploy/server/setup.sh" "$deploy/app.conf" "$host" --check | tee "$work/check.log"
! grep -q '^change: ' "$work/check.log" || fail "check mode changed something"
bash "$deploy/server/setup.sh" "$deploy/app.conf" "$host" 2>&1 | tee "$work/setup.log" || fail "setup"
timers_rest dictor
bash "$deploy/server/setup.sh" "$deploy/app.conf" "$host" 2>&1 | tee "$work/again.log"
! grep -q '^change: ' "$work/again.log" || fail "the second setup changed something"
grep -qx "Dictor__Hosting__PublicOrigin=https://$host" /etc/dictor/dictor.env || fail "the public address in the settings"

step "first release"
dictor-install-release "$work/$first.tar.gz" "$(sum "$first")" || fail "install"
expect "$(current)" "$first" "current release"
expect "$(stat -c '%a %G' /run/dictor/api.sock)" "660 dictor-proxy" "socket"
! ss -ltnp | grep -q '"dotnet"' || fail "Dictor listens on a TCP port"

step "the proxy: closed until the owner's address is in the list"
sleep 3
expect "$(web /health)" 403 "empty allowlist"
printf '@dictor_owner remote_ip 127.0.0.1/32 ::1/128\nhandle @dictor_owner {\n\timport dictor_upstream\n}\n' > /etc/caddy/dictor-allowlist.caddy
caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile >/dev/null && systemctl reload caddy
expect "$(web /health)" 200 "allowed address"
# /mcp: the proxy hands it on for this server only, and the app keeps it closed until the settings file opens it.
printf '@dictor_owner remote_ip 127.0.0.1/32 ::1/128 %s/32\nhandle @dictor_owner {\n\timport dictor_upstream\n}\n' "$own" > /etc/caddy/dictor-allowlist.caddy
systemctl reload caddy
mcp_from() { curl -sk --max-time 10 --resolve "$host:443:$1" -X POST -H 'Content-Type: application/json' -d '{}' -o /dev/null -w '%{http_code}' "https://$host${2:-/mcp}"; }
mcp_answers() {
  expect "$(mcp_from 127.0.0.1)" "$1" "the MCP path from this server"
  expect "$(mcp_from '[::1]')" "$1" "the MCP path from this server over IPv6"
  expect "$(mcp_from 127.0.0.1 /%6dcp)" "$1" "the MCP path percent encoded, from this server"
  expect "$(mcp_from "$own")" 403 "the MCP path from outside"
  expect "$(mcp_from "$own" /%6dcp)" 403 "the MCP path percent encoded, from outside"
  expect "$(mcp_from "$own" //MCP/)" 403 "the MCP path by slashes and case, from outside"
}
restart_dictor() {
  systemctl restart dictor
  for _ in $(seq 60); do [[ "$(web /health)" == 200 ]] && return; sleep 1; done
  fail "Dictor did not come back"
}
mcp_answers 404
cp -p /etc/dictor/dictor.env "$work/dictor.env"
printf '\nDictor__Mcp__AllowFromSameMachine=true\n' >> /etc/dictor/dictor.env
restart_dictor
mcp_answers 401
cp -p "$work/dictor.env" /etc/dictor/dictor.env
restart_dictor
expect "$(curl -sk --max-time 10 --path-as-is -o /dev/null -w '%{http_code}' "https://$host/a%2Fb/../mcp")" 404 "the MCP path by another spelling"
# The real .NET app behind the access list: the proxy reaches its socket without being in the app's group.
! id -nG caddy | tr ' ' '\n' | grep -qx dictor-proxy || fail "the proxy's user is in the app's group"

step "first setup of the owner, a filed letter and an open draft with their PDF"
answer="$(dictor-owner --setup-link 2>&1)" || fail "the owner command ($?): $answer"
# The command logs its start before the link.
link="$(sed -n "s|\r\$||; \|^https://$host/.*#code=|p" <<< "$answer" | head -1)"
[[ -n "$link" ]] || fail "no setup link in: ${answer//code=*/code=...}"
owner setup "$link"
expect "$(web /health)" 200 "health after requests through the proxy"
expect "$(cat "$work/body")" Healthy "the proxy's forwarded headers are taken"

step "upgrade to the second release"
dictor-install-release "$work/$second.tar.gz" "$(sum "$second")" || fail "upgrade"
expect "$(current)" "$second" "current release"
ls /var/backups/kc/dictor/dictor-pre-deploy-*.dump.age >/dev/null || fail "no backup before the upgrade"
owner session

step "backup, the owner is removed, restore with the files"
install -d -o dictor -g dictor -m 0700 /var/lib/dictor/files
echo "of the backup" > /var/lib/dictor/files/rehearsal-marker
chown dictor:dictor /var/lib/dictor/files/rehearsal-marker
dictor-backup nightly 2>&1 | tee "$work/backup.log" || fail "backup"
dump="$(written "$work/backup.log")"
# The reset runs while the service does not (docs/api.md).
systemctl stop dictor
dictor-owner --reset-owner --confirm >/dev/null || fail "reset of the owner"
systemctl start dictor
rm /var/lib/dictor/files/rehearsal-marker
for _ in $(seq 60); do [[ "$(web /health)" == 200 ]] && break; sleep 2; done
owner no-owner
dictor-restore "$dump" --identity /root/dictor-backup-identity.txt --files || fail "restore"
expect "$(cat /var/lib/dictor/files/rehearsal-marker)" "of the backup" "a file of the backup"
expect "$(sql 'SELECT count(*) > 0 FROM pg_tables WHERE schemaname = current_schema()')" t "tables"
# Password and authenticator code work again: the restored key ring still opens the stored secret.
owner login

step "back to the release before"
dictor-install-release --rollback || fail "rollback"
expect "$(current)" "$first" "rollback"
expect "$(web /health)" 200 "health after rollback"
owner login

echo
echo "All checks passed."
