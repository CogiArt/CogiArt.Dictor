# Dictor on a Linux server

State: Dictor is installed with the server scripts of CogiArt.Common (`common/CogiArt.Common/deploy/server`, README there), which
bring the unit, the Caddy site, the release switch with rollback, the nightly backup and the restore. CI rehearses this on a
throwaway Ubuntu machine with the real Dictor (`deploy/test/rehearsal.sh`). Nothing has been installed on a real server.

## Server mode

The default is the local mode (this computer only). `Dictor:Hosting:Mode=Server` switches to the server mode of CogiArt.Common; an
unknown value stops the start.

| Setting | Meaning |
|---|---|
| `Dictor:Hosting:PublicOrigin` | the public https address, required |
| `Dictor:DataRoot` | data folder (files, key ring, setup code, upload and preview folders) |
| `Dictor:Hosting:SetupCodeFile` | file of the one-time setup code; default `<DataRoot>/setup-code` |
| `Dictor:TimeZone` | IANA zone that decides the date on a letter; default: the zone of the machine (works in both modes) |
| `Dictor:Hosting:AllowedPrivateEndpoints` (list) | a local AI inside the network, each as host or address **with port**; see below |
| `Dictor:Mcp:AllowFromSameMachine` | `true` opens `/mcp` for programs of this server only (default: closed); `ratio-connect dictor` sets it after a yes |
| `Security:KeyRingCertificatePath`, `...Password` | required on Linux; setup creates both |

The library refuses every unsafe combination before the start: no https origin, a listener that is neither a unix socket only nor
behind a named private proxy network, an unencrypted key ring, data inside the app folder, the Development environment. In the server
mode the local parts are off: no redirect to the local host name, no instance secret for the desktop client. The first setup asks
for the setup code and forces an authenticator app.

A server refuses outgoing model and speech addresses that lead into its own network (loopback, private, link-local), except
the listed entries. A network, an entry without a port and a link-local address stop the start. The unit also denies link-local
traffic as a whole. `/health` says `Degraded` while requests arrive with forwarded headers the proxy setting did not take.

## What Dictor brings

`deploy/app.conf` (name, program, packages, limits) and `deploy/dictor.env.example` (the settings). `deploy/build-release.sh <out>`
builds `dictor-<version>.tar.gz` with `api/`, `deploy/` and in `deploy/server` the scripts of the pinned CogiArt.Common commit, and
prints the archive's SHA-256.

## Install

1. Build on a build machine: `deploy/build-release.sh <out>`; note the SHA-256 it prints (`RELEASE_SHA256=`).
2. Copy the archive into a folder only root can write to and check it **before** anything is unpacked, because `setup.sh` runs as
   root out of the archive: `echo "<sha256>  <archive>" | sha256sum --check`, with the sum of the build run, not the one out of the
   `.sha256` file beside the archive. Only then unpack its `deploy/` folder to a folder under `/root`.
3. The server needs `aspnetcore-runtime-10.0` and a current Caddy; setup installs what is missing from the configured package
   sources, so add the Microsoft or Caddy source first where the distribution lacks them. Start PostgreSQL if it is installed.
4. As root: `deploy/server/setup.sh deploy/app.conf <public-host> --check`, then without `--check`.
5. Check `/etc/dictor/dictor.env`. Keep a copy of `/etc/dictor/keyring-certificate.pfx`, its password and the backup key
   `/root/dictor-backup-identity.txt` outside the server, then remove the key from the server.
6. `dictor-install-release <archive> <sha256>`, then put your address into `/etc/caddy/dictor-allowlist.caddy` and reload Caddy.
7. `dictor-owner --setup-link` shows the link of the first setup.

Upgrade: `dictor-install-release` with the next archive and the sum of its build run; it checks the sum before it unpacks. It installs the app only (see below for `deploy/`). Back: `dictor-install-release --rollback`. Backup and restore:
`dictor-backup`, `dictor-restore <dump> --identity <key> [--files]`. Details and the way back by hand: the README of the scripts.

**After an upgrade run setup once more** when `deploy/app.conf` or `deploy/server` changed (a new release says so at the end of its
installation): `bash /opt/dictor/current/deploy/server/setup.sh /opt/dictor/current/deploy/app.conf <public-host>`. The proxy site, the
unit and the role's connection limit come from there, not from the release. An existing `dictor.env` is never rewritten: add
`Maximum Pool Size=30` to its connection string by hand.

## Owner commands

`dictor-owner <arguments>` runs Dictor's own command line with the settings and the user of the service. `--setup-link` shows the
link of the first setup; `--reset-owner` tells whether an owner exists, `--reset-owner --confirm` removes the owner's sign-in (stop
the service before, start it afterwards).

## The house on the same server

The house (`HOUSE_APP` in `deploy/app.conf`) says who signs in to Dictor; Dictor needs no setup and no password of its own
then. Set up the house first, start both once. The setting `Auth__SignInAtHouse` in `/etc/dictor/dictor.env` (default off) decides whether
the pairing hands the sign-in over; with it on Dictor takes no password of its own and stays closed until it is paired. As root in one line:

```
set -o pipefail
cogiart_home-owner --pair-offer Dictor --return-origin https://<host of Dictor> | dictor-owner --link-to-house
```

`dictor-way-back` takes the sign-in back, also when the house is gone: it turns the setting off, and a new password is chosen through the
setup link.

A restore of Dictor or of the house ends the pairing; pair again.

## Ratio on the same server

Ratio may use Dictor's tools: `ratio-connect dictor` asks once and does the rest (docs/server.md of Ratio, "Connections between apps" in
the README of the scripts). Dictor knows only this one app, with the scope of its own orders: it sees and changes the drafts it started
itself, and releases nothing. The token stands in the list of the settings, where the owner can revoke it at any time; after that only a
new yes with `--again` connects anew. By hand: `dictor-owner --app-token status ratio` shows the state, `dictor-owner --app-token deny
ratio` ends the access.

After `dictor-restore` the access has ended and the command prints how to connect anew.

## Before the server is reachable

- A security review of the server mode, the unit and the proxy.
- `/mcp` answers only programs of this server (`SAME_SERVER_PATHS` at the proxy, and in the app once the setting allows it): it
  takes a token only, there is no OAuth.
- CI converts a short letter under the service's sandbox; not verified: a preview of a large deck within `MemoryMax`, real memory use.
