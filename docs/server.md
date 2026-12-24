# Dictor on a Linux server

State: the pieces to install Dictor exist and are tested in CI (server mode, unit, archive). Nothing has been installed on a real
server. The reverse proxy, the database backup, the release switch and the rollback are not part of this repository yet.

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
| `Security:KeyRingCertificatePath`, `...Password` | required on Linux, see `deploy/create-keyring-certificate.sh` |

The library refuses every unsafe combination before the start: no https origin, a listener that is neither a unix socket only nor
behind a named private proxy network, an unencrypted key ring, data inside the app folder, the Development environment. In the server
mode the local parts are off: no redirect to the local host name, no instance secret for the desktop client. The first setup asks
for the setup code and forces an authenticator app.

A server refuses outgoing model and speech addresses that lead into its own network (loopback, private, link-local), except
the listed entries. A network, an entry without a port and a link-local address stop the start. The unit also denies link-local
traffic as a whole. `/health` says `Degraded` while requests arrive with forwarded headers the proxy setting did not take.

## Owner commands

Both read the settings file, so they see the installation the service sees:

```bash
sudo systemd-run --wait --pipe -p User=dictor -p Group=dictor-proxy -p SupplementaryGroups=dictor \
  -p EnvironmentFile=/etc/dictor/dictor.env -p WorkingDirectory=/opt/dictor/current/api \
  /usr/bin/dotnet /opt/dictor/current/api/CogiArt.Dictor.Api.dll --setup-link
```

`--setup-link` shows the link of the first setup; `--reset-owner` tells whether an owner exists, `--reset-owner --confirm` removes
the owner's sign-in (restart the service afterwards).

## Install (by hand)

1. Build on a build machine: `deploy/build-release.sh <out>`; copy the archive and its `.sha256` to the server and check the sum.
2. Packages: `aspnetcore-runtime-10.0`, PostgreSQL, LibreOffice (no GUI), `fonts-crosextra-carlito`, `tzdata` (the zones of
   `Dictor:TimeZone`; without it the start is refused).
3. Users and folders: system user `dictor`, group `dictor-proxy` (only other member: the proxy's user), `/opt/dictor/releases` and
   the link `/opt/dictor/current` (root), `/var/lib/dictor` (dictor, 0700), `/etc/dictor`.
4. Database: role and database `dictor`, peer sign-in over the local socket; `REVOKE CONNECT ... FROM PUBLIC`.
5. `/etc/dictor/dictor.env` from `dictor.env.example` (root:dictor 0640), then `create-keyring-certificate.sh`. Keep a copy of the
   certificate and its password outside the server.
6. `deploy/systemd/dictor-api.service` to `/etc/systemd/system/`, enable and start. `GET /health` answers over the socket with the
   public host name.

## Before the server is reachable

- The proxy gives the site its own name, talks to `/run/dictor/api.sock`, starts with a closed address allowlist, and allows a
  request body of about 51 MB (five attachments of 10 MB).
- A security review of the server mode, the unit and the proxy.
- `/mcp` must stay behind the allowlist: it takes a token only, there is no OAuth.
- CI converts a small text file under the sandbox of the unit; not verified: a preview of a large deck within `MemoryMax`, real memory use.
