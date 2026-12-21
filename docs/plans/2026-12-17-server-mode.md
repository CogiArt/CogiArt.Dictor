# Dictor on a server, the PC shell as client: plan (2026-12-17)

Status: **plan only, no code.** Written on PC 1 (`HOERBIPC`) against Dictor `main` at `b98b87c` (MCP plan) with the MCP build of
another session running in the same tree. Nothing here is built, deployed or tested.

Evidence marks, as in the design spec: **[code]** = read today in the Dictor or Auditus source; **[doc]** = read today in a repo
document (named); **[KS 2026-12-07]** = DevKnowledge entry `cogiart-auditus-internet-login-server-move-2026-12-05.md`, state of that
date; **[Auditus code]** = read today in `C:\SourceCode\CogiArt.Auditus` by a research sub-agent (file references given; line
numbers approximate), not re-read by me; **[unverified]** = my knowledge or inference, to be checked at
build time.

Owner decisions of 2026-12-17 this plan builds on: Dictor also runs on a server; the Tauri shell (circle, bar, `/w`) is its client;
exactly one owner per server, like Auditus; Klacks.Stt runs on the Dictor server, the mic records in WebView2 on the PC and the audio
goes to the server; local mode (all on one PC, loopback) keeps working unchanged; Dictor never sends; MCP must work in server mode,
OAuth for remote clients (claude.ai, ChatGPT) is a later slice; a coming third app (Hermes-like master agent) talks to Dictor and
Auditus through MCP.

Decisions already taken earlier and **not reopened here** (spec `C:\SourceCode\docs\superpowers\specs\2026-12-16-dictor-design.md`):
E13 (Dictor on the same host as Auditus, own OS user, own DB role, own key ring, own Caddy site), E15/E16 (files reach the PC only by
the device fetching them, never by the server reaching the PC; no cloud folder, no Synology), Z16 (client pairing: click in the
settings plus a mandatory confirmation in the client; device code as the fallback). **Superseded:** the spec's "no local mode"
(section 1, "later") is replaced by today's "local mode stays unchanged".

## 0. Summary of the recommendation

1. **One switch** `Dictor:Deployment:Mode = Local | Server` (default `Local`, today's behaviour byte for byte). Server mode is
   Auditus' internet mode, copied and cut: the API listens **only on a Unix socket** behind Caddy (TLS, HSTS, IP allowlist), never on a
   public TCP port; `PublicOrigin` must be `https://<dotted DNS name>`; forwarded headers are trusted only from the socket; the start
   fails closed on every unsafe or missing setting.
2. **Auth for the internet:** cookie `__Host-dictor_session` (always Secure, SameSite=Strict, HttpOnly); writes need
   `X-Dictor-Request` **and** `Origin` equal to the public origin; first-owner setup only with a one-time **setup link**
   (`<PublicOrigin>/setup#code=…`, printed by the install script, not a log line); a **persistent** sign-in brake per client address and
   global plus a rate limiter and a sign-in log; a session sweeper. A second factor (passkey or TOTP, as Auditus) is **required before
   the allowlist opens**; until then the Caddy allowlist (owner's IPs only) is the gate.
3. **Shell pairing in two steps:** first a local "Server verbinden" page in the shell (address entry, https only, large host-name
   confirmation, then the owner signs in inside WebView2); the Z16 link-and-code pairing and the device token come later with the
   installer, the single-instance guard and the PC-folder fetch (E15). The **TLS certificate is the server's proof** in server mode; no
   pinning; the loopback instance ping stays for local mode only and answers 404 in server mode.
4. **Speech:** Dictor uses the host's existing Klacks.Stt service (`auditus-stt`, `127.0.0.1:5095`) with **its own client key**
   (`Stt:ClientKeyFile`); no second Stt instance (about 1.45 GiB RAM each on an 8 GB host). The mic stays in WebView2 on the PC; https is
   a secure context.
5. **Files on the server:** every path explicit under `/var/lib/dictor` (no `%LOCALAPPDATA%` fallback in server mode), LibreOffice
   from Ubuntu packages plus the Carlito font, key ring protected by a certificate (fail closed), nightly encrypted backup of DB, files and
   key ring, fetched by the PC.
6. **Deploy native, like Auditus** (no Docker on that host, owner decision for Auditus 2026-12-05): systemd, Caddy, PostgreSQL over
   the Unix socket with peer authentication for a role `dictor` (this closes review item M3 for the server), release folders with a
   `current` symlink and rollback. Docker compose is the rejected alternative for this host; it stays an option for customer installs.
7. **MCP in server mode:** the same bearer token as locally, over `https://<host>/mcp`, behind the same allowlist (Auditus switches
   MCP off in internet mode; the divergence and its reason are in section 7). OAuth 2.1 for claude.ai and ChatGPT is a later slice that
   needs the second factor and an allowlist exception for `/mcp`, `/oauth/` and `/.well-known/`.
8. **Shared code:** server hardening, owner auth (brake, setup link, passkey/TOTP), device pairing and MCP OAuth are the same problem in
   Auditus, Dictor and the third app. Dictor copies from Auditus now (with a divergence list) and files four CogiArt.Common requests
   for PC 2 (section 11).

## 1. Mode switch and start refusals

### 1.1 Facts today

- `LocalBindingCheck.ThrowUnlessLoopback` runs first in `Program.cs`: every `urls` entry must be loopback or `localhost`; `http_ports`,
  `https_ports` and `Kestrel:Endpoints` are refused. [code: `Presentation/Hosting/LocalBindingCheck.cs`]
- `appsettings.json`: `Urls = http://127.0.0.1:5090`, `AllowedHosts = localhost;127.0.0.1`. [code]
- `CanonicalLocalHostMiddleware` answers `localhost` with 308 to `127.0.0.1:5090`. [code]
- `LocalBindingGuardTests` scans every config file for non-loopback URLs, port keys and the tokens `UseUrls(` / `ListenAnyIP(`. [code]
- Auditus: `Auditus:Deployment:Mode = Local | Internet`, `PublicOrigin`, `TrustedProxyNetwork`, `InternetModeStartupCheck` fail closed;
  since `e19511d1` the API listens in internet mode only on `/run/auditus/api.sock` (0660, group `auditus-proxy` = Caddy); forwarded
  headers only for connections without an IP (the socket), one hop; mixed or loopback-network setups refused. [KS 2026-12-07]

### 1.2 Decision

**`Dictor:Deployment:Mode`** with the values `Local` (default) and `Server`. In `Local` nothing changes: same gate, same middleware,
same cookie, same instance ping. Reason: the owner requires local mode unchanged, and the security review relies on the loopback gate.

Server mode settings (all from `/etc/dictor/dictor.env`, never from a file in the repository):

| Setting | Rule in server mode | Reason |
|---|---|---|
| `Dictor:Deployment:SocketPath` | required, absolute, e.g. `/run/dictor/api.sock`; the only listener | no TCP port means no direct access bypassing Caddy, and no loopback caller that could pose as "local" (see instance ping) |
| `urls`, `http_ports`, `https_ports`, `Kestrel:Endpoints` | must be empty | one listener, set in code |
| `Dictor:Deployment:PublicOrigin` | required: `https://` + DNS name with a dot, no port other than 443, no path, not `localhost`, not an IP | cookies, Origin check, passkeys (later) and OAuth metadata all hang on this one origin |
| `AllowedHosts` | must equal the host of `PublicOrigin` exactly | host header attacks; no `*` |
| `ConnectionStrings:Default` | required; must use the Unix socket (`Host=/var/run/postgresql`) and no password | own role with peer auth (section 6) |
| `Files:Root`, `Preview:ProfilePath`, `Preview:SofficePath`, `Security:KeyRingPath`, upload temp folder | each required and absolute; none may lie below the release folder | no `%LOCALAPPDATA%` fallback on Linux; releases are replaced on every update |
| `Security:KeyRingCertificatePath` (+ password from the env file) | required | on Linux the key ring is not encrypted at all today (`DataProtectionSetup`: DPAPI only on Windows) [code] |
| `Speech:LocalSttUrl` | loopback only, or empty | the Stt service is on the same host |

**Start refusals (fail closed, one sentence per problem, like `LocalBindingCheck.FindProblems`):** any rule of the table broken; server
mode on Windows (not supported in this plan; Windows is the local mode); `ASPNETCORE_ENVIRONMENT=Development` in server mode; a
`Security:InstanceSecretPath` set in server mode (the ping is off there); an existing owner without a second factor once the second
factor is built (as Auditus `InternetModeOwnerStartup`) [KS 2026-12-07].

**Start warning** (log, every start) while the second factor is not built: "Server mode without a second factor: keep the Caddy
allowlist closed."

### 1.3 What changes per component in server mode

| Component | Local (today, unchanged) | Server |
|---|---|---|
| Binding | `http://127.0.0.1:5090` | Unix socket only (`ListenUnixSocket` in one setup file) |
| `CanonicalLocalHostMiddleware` | on | not registered (there is no `localhost`) |
| Forwarded headers | none | `UseForwardedHeaders` first in the pipeline, `X-Forwarded-For` and `-Proto` only, `ForwardLimit = 1`, accepted only when the connection has no remote IP (the socket); Caddy overwrites, never appends, `X-Forwarded-For` |
| HSTS | none | `max-age=31536000` (Auditus: 1 year) [KS]; set by the API, so it holds even if the Caddy site is copied wrong |
| Session cookie | `dictor_session`, Secure same as request | `__Host-dictor_session`, `CookieSecurePolicy.Always` |
| Request guard | header + Sec-Fetch-Site | plus: a write whose `Origin` is present and not exactly `PublicOrigin` = 403 (Auditus' rule [Auditus code]). An absent `Origin` is not refused by this rule, because `/mcp` refuses every request **with** an `Origin` (`McpOriginRule`) and MCP clients send none; `/mcp` keeps its own rule and is exempt from this one. Browser writes still need the custom header, which a cross-site form cannot set |
| Instance ping | loopback HMAC proof | route answers 404, secret file not written |
| Setup | anonymous while no owner | requires the setup code (section 2) |

**Trap named by the review of this plan:** `SessionAuthenticationSetup` uses `CookieSecurePolicy.SameAsRequest` [code]. Behind a proxy the
request reaching Kestrel is plain http over the socket; without the forwarded proto the cookie would go out without `Secure`. Server
mode therefore pins `Always` and does not rely on the forwarded scheme for the cookie.

## 2. Auth hardening for internet exposure

### 2.1 Facts today

- Password only, min 12 / max 128 characters (`OwnerPasswordRules`) [code]; sessions server-side, idle 48 h, absolute 7 days, cookie
  never slides (`OwnerSessionDefaults`) [code].
- `LoginBrake`: one process-wide in-memory counter, 4 free failures, then 1 s doubling to 60 s, 429 with `Retry-After`; a restart clears it
  [code]. In server mode this is both too weak (restart clears it, no per-address view) and a lock-out lever (any stranger locks the
  owner out for 60 s at a time with one global counter).
- Setup is anonymous while no owner exists (decision recorded in HANDOFF, valid for loopback only) [doc: HANDOFF row Security fixes].
- HANDOFF: "No sign-in brake … needs a brake before any server deployment"; "No session sweep" [doc].
- Auditus (internet mode): setup code 80 bit, delivered as a **setup link** `<PublicOrigin>/setup#code=…` at the end of the install
  (`auditus-setup-link`), not in the journal, because the owner failed with "code in server log" on the first real setup; global setup-code
  brake after 6 wrong codes (15 min, a DoS lever, mitigated by the allowlist); persistent `auth_throttle` per address (IPv6 /64) and
  global, escalation 15 min doubling to 24 h in internet mode; `sign_in_event` log 180 days; ASP.NET rate limiter 30/min per address on
  setup, login, password, step-up; TOTP and passkeys (Fido2 4.3.3, RP-ID = host of `PublicOrigin`), internet mode refuses to start for
  an owner without either; recovery codes with a restricted recovery session. [KS 2026-12-07]
- Auditus code details [Auditus code]: the setup code is 16 characters (about 80 bit, `SetupCodeRules`), only its SHA-256 is held in
  memory (`SetupCodeGate`), the code file is `setup-code.txt` 0600 next to the key ring, valid at most 7 days, a restart keeps it, never
  logged; `deploy/auditus-setup-link` asks the API over the socket whether setup is open and prints the link; setup answers 404 in
  internet mode once an owner exists. Brake numbers (`AuthThrottleDefaults`): per address 5 failures in 15 min lock it 15 min; the
  password route globally 10 in 24 h lock 15 min, doubling up to 24 h in internet mode; recovery codes own counters; passkeys an own
  per-address counter so a password lock never closes them. Rate limiter 30 per 60 s per address (IPv6 /64), internet mode only
  (`SessionRateLimitSetup`).

### 2.2 Decisions

| Topic | Decision | Reason |
|---|---|---|
| Cookie | `__Host-dictor_session`, Secure always, SameSite=Strict, HttpOnly, Path=/ | `__Host-` binds the cookie to the exact host, no Domain attribute can widen it; Strict is fine because Dictor has no inbound cross-site links that need a session |
| CSRF | keep `X-Dictor-Request: 1` and the Sec-Fetch-Site rule; add `Origin == PublicOrigin` on writes | three independent checks, the same as Auditus' crosscut review found sound [KS] |
| First owner | **setup link** as Auditus: 80-bit one-time code, only its hash in memory, file `/var/lib/dictor/setup-code.txt` 0600 owned by `dictor` while no owner exists (max 7 days); `dictor-setup-link` prints `<PublicOrigin>/setup#code=…` (fragment: never reaches the server or Caddy logs); the UI takes the code and removes it from the address bar; never logged; setup answers 404 once an owner exists; brake: 6 wrong codes → 15 min for everyone, a restart lifts it (known DoS lever, mitigated by the allowlist) | a code in the log was proven unusable for the owner; a stranger who reaches the setup page before the owner (allowlist forgotten) cannot claim the server without it |
| Brake | persistent table `auth_throttle` (copy Auditus' numbers): per client address (IPv6 /64) 5 failures in 15 min → 15 min; globally 10 in 24 h → 15 min, doubling up to 24 h in server mode; local mode keeps today's in-memory brake | survives restarts; per address so one attacker does not lock the owner out on his first try; the global counter is the ceiling for distributed guessing |
| Rate limiter | ASP.NET fixed window 30/min per address on `api/session/*` (server mode only) | the PBKDF2 hash costs CPU; Auditus found the DB connection flood without it [KS] |
| Sign-in log | table `sign_in_event` (closed vocabulary, client address, 180 days) + settings tile "Anmeldungen" | the owner must see foreign attempts; needed for the privacy text anyway |
| Sweeper | hosted service deletes ended `owner_session` rows (every 6 h, keep 30 days), the throttle rows and old log rows | open HANDOFF item; unbounded tables on a server |
| Session lifetime | unchanged: idle 48 h, absolute 7 days, at most 10 active sessions, the longest unused gives way (`OwnerSessionDefaults.MaxActive`) [code] | matches Auditus; the shell keeps one session per PC |
| Password rules | unchanged (12–128) | length is the rule that matters; a second factor carries the rest |
| Second factor | **copy Auditus' TOTP + passkeys + recovery codes as a separate slice (A12)**; server mode refuses to start for an owner without one once A12 is in | password-only on the internet is what Auditus refused; see open decision O3 |
| Fresh sign-in | step-up (fresh second factor within 15 min) for: changing the model URL or key, creating an MCP token, creating a pairing code | these are the exfiltration levers (Auditus crosscut finding 4: LLM base URL without step-up) [KS] |

**Passkeys inside the shell:** WebAuthn in WebView2 with Windows Hello is **[unverified]**; TOTP works in any WebView. A12 therefore
keeps TOTP available, and the live test (section 10) includes a passkey sign-in in the shell's `/w` window.

## 3. Shell pairing

### 3.1 Facts today

- `server_url.rs` is the one place for the address: https to any host, http only to loopback; reduced to the origin; invalid → default
  `http://127.0.0.1:5090/` [code]. The address lives in `%APPDATA%\com.cogiart.dictor.shell\shell-settings.json` and is read
  **once at start** (`SettingsStore::load`) [code]. No UI to change it [doc: HANDOFF].
- `reachability.rs`: for http + loopback the shell checks the HMAC instance proof from `%LOCALAPPDATA%\CogiArt.Dictor\instance-secret`;
  for https it only checks a TCP connect [code].
- The bar and `/w` load the remote page with **no Tauri IPC**; signals are same-origin navigations to reserved paths (`/bar/__ready`,
  `/__shell/mic-reset`, …) classified against the server origin [code: `bar_signal.rs`, `shell_signal.rs`]. These work for an https
  origin unchanged (they compare origins, not hosts).
- `permission::decide` grants the microphone to whatever page asks, without looking at the origin [code]. Navigation is restricted to
  the server origin, so today only server pages can ask; still a single point.
- Mic reset clears the WebView2 permission for "the server origin" [code: `mic_permission.rs`]; it works for an https origin as is.
- No single-instance guard, no installer, no code signing, no URL scheme registration [doc: HANDOFF].

### 3.2 Decisions

**Step 1 (this plan, slice C): manual connect.** A new **local** shell page "Server verbinden" (local content like the circle, own
capability with exactly one command `connect_server`), reachable from the tray and from the red circle's tooltip.

1. The owner types the address (e.g. `dictor.heribertgasparoli.ch`; `https://` is added, http is offered only for loopback, as
   `parse_server_url` rules today).
2. The shell resolves and opens a TLS connection (system trust store, normal host-name check), then calls `GET /api/instance/kind`
   (new anonymous route, both modes: `{"app":"dictor","mode":"server|local"}`), so a typo that lands on another web server is named
   as "kein Dictor-Server". This is a usability check, **not** a proof.
3. Confirmation, mandatory: "Mit Server **dictor.heribertgasparoli.ch** verbinden?" with the host name large (spec 5.11 step 3).
4. The shell saves the address, closes and re-creates the bar and `/w` windows on the new origin (instead of today's "read once at
   start"; simpler alternative if re-creation proves fiddly: restart the shell process), and opens `/w`, which shows the sign-in.
5. The owner signs in **inside WebView2**; the session cookie lives in the shell's WebView2 profile. No token is stored by the shell.

Why no device token in step 1: the bar and `/w` are just the web UI; the cookie is enough and is already HttpOnly, Secure and
host-bound. A device token is needed only when the shell's own Rust core talks to the server (the PC-folder fetch of E15), so it comes
with that slice.

**Step 2 (later, slice C6, after installer + single-instance guard): Z16 as decided.** "Diesen PC verbinden" in the settings
(fresh sign-in) makes a one-time code (short-lived, single use, bound to the session) and opens `dictor://connect?server=…&code=…`;
the shell shows the confirmation, then trades the code for a **device token** (Windows credential store), used only by the fetch routes
of E15. Fallback: device-code flow (the shell shows a short code, the owner confirms it in a signed-in browser). This needs the scheme
registered by an installer and a single-instance guard (a second process would otherwise receive the link). QR is not needed: the
client is a PC, the link or the typed address is shorter than a camera step.

**Server identity for https: the certificate is enough, no pinning.** The WebView2 and the shell's probe both verify the certificate
chain and host name against the system store; an attacker would need a valid certificate for the owner's host. Pinning would break at
every Let's Encrypt renewal (about every 60 days) [unverified: Caddy's default renewal window] and would need an update channel of its
own. The loopback instance ping stays exactly as today for local mode (it solves a problem https does not have: anyone can bind a
loopback port, nobody can get a certificate for the owner's name). In server mode the ping route answers 404: behind Caddy every
connection would otherwise look like a local one, and there is no secret file on the PC to check against anyway.

**Mic permission:** `permission::decide` takes the requesting origin (if the Tauri permission callback exposes it [unverified], else
the current URL of the requesting window) and allows the microphone only for the configured server origin. WebView2 `getUserMedia`
needs a secure context: `https://` is one, `http://127.0.0.1` is one too [unverified for WebView2, true for Chromium]. The server's
`Permissions-Policy: microphone=(self)` and its CSP (`connect-src 'self'`) need no change [code: `SecurityHeaderValues`]. The shell's
own CSP covers only local pages and stays.

**Downloads:** the released `.docx`/`.xlsx` comes through the default WebView2 download (to the user's Downloads folder), which is not
yet tested at all [doc: HANDOFF]. Part of the live test; if WebView2 asks nothing and saves silently, that is acceptable for step 1.

## 4. Speech

- Facts: Klacks.Stt is a .NET service with a Docker image and a native Windows/Linux mode; optional admin key plus a client-key file;
  refuses any request with an `Origin` header; `AllowedHosts` defaults to `localhost;127.0.0.1;klacks-stt`; 25 MB request limit, 2
  transcriptions at once, 4 waiting [doc: `Klacks.Stt/README.md`]. On the Auditus host it runs natively as `auditus-stt` on
  `127.0.0.1:5095`, pinned by commit; measured 0.58 s for 7.4 s of audio, about 1.45 GiB RAM [KS 2026-12-07].
- **Decision: share the host's Stt with an own client key** (spec E13 table, row "Sprache"). Dictor: `Speech:LocalSttUrl =
  http://127.0.0.1:5095/`, `Speech:ApiKey` = Dictor's client key from the env file. A second instance would cost about 1.45 GiB of an
  8 GB budget that is already estimated at 7.4 GB of limits [doc: spec section 3].
- Today `auditus-stt` is closed by the admin key `Stt__ApiKey` (`/etc/auditus/stt.env`), which Auditus also sends [Auditus code]. Adding
  `Stt:ClientKeyFile` with Dictor's key is a change to an Auditus-owned service on the shared host: Auditus keeps working with the admin
  key (client keys only add callers [doc: Stt README]), but the step belongs in Auditus' `server-setup.sh` or a shared host script,
  agreed with whoever runs Auditus' deploy. Dictor never gets the admin key.
- The owner's "Stt runs where Dictor is installed" is met: the PC never talks to Stt; WebView2 records, the page posts the audio to
  Dictor's speech route over https, Dictor calls Stt over loopback.
- If the owner later puts Dictor on a host of its own, the same Stt release is installed there natively (same steps as Auditus'
  `auditus-stt` unit), not via Docker.
- Latency: upload time of the recording plus the measured recognition time. The recording format the UI sends is **[unverified]**
  (WAV 16 kHz mono is about 32 KB per second, so 20 s ≈ 640 KB, well under a second on a normal uplink). Live-measure in section 10.
- Caddy must allow the transcription body size (at most a few MB) and the voice output answer (a WAV, streamed).
- Dictor's outbound guard already allows the library's Stt callers [doc: HANDOFF row F3]; nothing to widen.

## 5. Files, LibreOffice, key ring, backups

| Item | Local (unchanged) | Server |
|---|---|---|
| Files | `%LOCALAPPDATA%\CogiArt.Dictor\files` | `/var/lib/dictor/files` (0700, user `dictor`); never served by Caddy directly (spec E13) |
| Upload temp | `%LOCALAPPDATA%\CogiArt.Dictor\upload-temp` | `/var/lib/dictor/upload-temp`, emptied at start (as today) |
| LibreOffice | `C:\Program Files\LibreOffice\program\soffice.exe` | Ubuntu packages `libreoffice-writer-nogui`, `libreoffice-calc-nogui` [unverified package names on 26.04], `fonts-crosextra-carlito` (Calibri metrics), `fonts-liberation`; `Preview:SofficePath=/usr/bin/soffice`; profile `/var/lib/dictor/lo-profile` |
| Key ring | `%LOCALAPPDATA%\CogiArt.Dictor\keyring`, DPAPI | `/var/lib/dictor/keyring`, `ProtectKeysWithCertificate` (certificate in `/etc/dictor`, password in the env file), start check fail closed (Auditus `KeyRingProtectionCheck`) [KS] |
| Instance secret | written | not written |

- The preview converter starts `soffice` and kills its own process tree on timeout [code]. Killing a process tree, the profile URL form
  and LibreOffice's first-run time are Windows-tested only: **a Linux test run of the 4 `LibreOffice` tests on the build runner is
  part of task B6.** Spec item for later (P2): a separate OS user `dictor-convert` without network; in this plan the converter stays
  in the API process's systemd sandbox (`PrivateNetwork` is not possible for the API itself, it needs the model and Stt).
- Memory: one conversion at a time already holds [code]; systemd `MemoryMax=1G` for the API (spec budget).
- Backups: copy Auditus' nightly job: `pg_dump` of `dictor` + tar of `/var/lib/dictor/files` + the key ring, each age-encrypted,
  14 days, fetched by the owner's PC through a restricted SSH user (`restrict,command=`) [KS]. New compared to Auditus: the files
  folder (filings are the owner's documents). The setup-code file is excluded. Without the key ring the stored model key cannot be
  decrypted; without the certificate password the key ring cannot be read: both belong in the owner's password manager.
- Retention: unchanged (drafts and filings stay until the owner deletes; dropped draft files are deleted as today). The privacy text
  must name the backup copies and their 14 days.

## 6. Deploy

- **Native, like Auditus.** Reasons: the owner decided "no Docker" for that host on 2026-12-05 and Docker is disabled there [KS];
  Dictor on that host (E13) must fit that decision; one operating model for both apps (same Caddy, same PostgreSQL cluster, same
  backup pattern, same deploy scripts). Docker compose (Dictor + Postgres + Stt + LibreOffice image) would be the easier customer
  install, but is a separate later topic and would need its own image pipeline.
- Auditus also has a Docker Compose **company-server** variant (`company-server/templates/compose.base.yaml`, `instance.compose.yaml`,
  `install-server.sh`, Caddy container, per-instance Postgres role with scram-sha-256, shared `auditus-stt` service at
  `http://auditus-stt:8000/`) [Auditus code]; its guide `docs/company-server.md` is referenced but was not found. That is the precedent for
  a later Dictor customer install (O9), not for the owner's host.
- Copy and adapt Auditus' `deploy/` (`deploy/Caddyfile`, `deploy/systemd/`, `server-setup.sh`, `deploy.ps1`, `build-release.sh`,
  `install-release.sh`, `backup.sh`, `fetch-backup.ps1`, `create-keyring-certificate.sh`, `auditus-setup-link`, `auditus-reset-owner`)
  [Auditus code]: `server-setup.sh` (users,
  folders, apt packages, units, Caddy site), `build-release.sh` (on the Hostinger build runner; `dotnet publish -r linux-x64`,
  `npm ci --ignore-scripts`, UI into `wwwroot`), `deploy.ps1` on the PC (fetches the tarball, checks name and commit line),
  `install-release.sh` (`releases/<name>`, `current` symlink, keep 3 for rollback, migrations run at API start as today), `dictor-setup-link`,
  `dictor-reset-owner` (Linux reset, one SQL in one place, guard-tested), backup and fetch scripts, `docs/deployment.md`.
- systemd `dictor-api.service`: user `dictor`, `RuntimeDirectory=dictor` (socket `/run/dictor/api.sock` 0660, group `dictor-proxy`
  with Caddy), `SystemCallFilter=@system-service`, `ProtectProc=invisible`, `ProtectSystem=strict` with `ReadWritePaths=/var/lib/dictor`,
  `MemoryMax=1G`, `EnvironmentFile=/etc/dictor/dictor.env` (root:dictor 0640).
- Caddy site `dictor.<domain>` in the same Caddy process: TLS automatic, HTTP/3 off, `Server` header removed, IP allowlist file `/etc/caddy/dictor-allowlist.caddy` (empty = everything 403 until the
  owner fills it), `reverse_proxy unix//run/dictor/api.sock`, overwrite `X-Forwarded-For`. **Limits and timeouts must fit Dictor** and differ
  from Auditus' (header 10 s / body 60 s / idle 2 min, request body max 16 MB [Auditus code: `deploy/Caddyfile`]): the body limit must be
  at least 52 MB on the order routes, an order request waits up to the model's 120 s plus preview, and a
  multipart order may be 51 MB [doc: api.md]. Body read timeout ≥ 5 min (51 MB over a 2 Mbit/s uplink takes about 3.5 min) and no
  response-header timeout below 180 s. Which Caddy timeout applies to "upstream thinks for 120 s" is **[unverified]**; task B2 tests it
  with a delayed stub before the first real order.
- **Database:** role `dictor`, database `dictor` (the `dictor*` name gate stays) [code], peer authentication over the Unix socket,
  `CONNECT` on `dictor` revoked from `PUBLIC` and from the Auditus role, and on Auditus' database from `dictor` (spec E13). This
  closes the open part of review M3 for the server. Local mode keeps the dev credentials (README says dev only).
- **Updates:** `deploy.ps1` per release, same as Auditus; no auto-update on the server. The shell is updated separately (installer is a
  later slice).
- Hostname: `dictor.heribertgasparoli.ch` (owner 2026-12-16, spec). **The zone has a wildcard `*.klacks-software.ch` that points to
  Klacks production** [KS]: until the owner adds A and AAAA records for `dictor` at Hostpoint, that name reaches Klacks production.
  Nothing may be installed, no certificate requested and no shell paired before those records exist. DNS is the owner's step.

## 7. MCP in server mode

**Update 2026-12-18:** Dictor's own MCP code is gone; tokens, sign-in, the Origin refusal, brakes, call limits and jobs are now the
MCP area of CogiArt.Common (`common/CogiArt.Common/README.md`, section 8). `McpGateMiddleware`, `IMcpBrakeKeySource` and the token
table named below no longer exist in Dictor; the brake keys on the remote address inside the library (`McpFailureBrake`), so A13's
forwarded-address condition is now a library question (forwarded headers, hosting section 10). Hosting is the library's Local mode
with the Origin rule on the session cookie; server mode would switch `Hosting.Mode` there. The facts below are the state of
2026-12-17.

### 7.1 Facts

- The MCP plan (`docs/plans/2026-12-17-mcp.md`, being built now) puts `POST /mcp` on the loopback listener with an own bearer token
  scheme (`dictor_mcp_…`, SHA-256 stored, 90 days, at most 10, revocable), refuses any request with an `Origin` header, 60 calls/min and
  20 writes/h per token, a failed-sign-in throttle per client address, and no tool can release, file, discard or send [doc]. Code for it
  is landing in `Application/Mcp` and `Presentation/Mcp` [code: folder listing].
- Auditus: MCP is **hard off in internet mode** (404 for `/mcp`, token management refused) until OAuth (Auditus MCP design M3) is built
  [KS 2026-12-07].
- Auditus code: MCP uses `ModelContextProtocol.AspNetCore` 2.4.0, stateless, tokens only, and an **Origin allowlist**
  (`Auditus:Mcp:AllowedOrigins`) instead of a blanket refusal; in internet mode `/mcp` is 404 and token creation 409
  (`McpGateMiddleware`); no OAuth, no client registration, no `.well-known` metadata [Auditus code].
- Klacks.Api: OAuth 2.1 since 2026-06-12: protected-resource metadata at `/.well-known/oauth-protected-resource`, RFC 8414 metadata,
  dynamic client registration `/oauth/register`, login and consent `/oauth/authorize` (antiforgery), `/oauth/token` with PKCE S256 and
  single-use codes (5 min); the access token is a PAT (`oauth:<client>`, 30 days, revocable); one scope `mcp:tools`; `Mcp:PublicBaseUrl`;
  nginx routes `= /mcp` (no buffering, HTTP/1.1, 3600 s), `/.well-known/oauth-` and `/oauth/` [doc: `.claude/rules/mcp-server.md`].

### 7.2 Decisions

- **Slice A13: tokens work over https in server mode** (diverges from Auditus). Reasons: Dictor tokens reach only order texts and
  drafts and can neither release nor send, while an Auditus token reads the owner's whole communication; the owner wants MCP in server
  mode and the third app needs it; tokens are 256-bit random, hashed, short-lived and revocable. Conditions: `/mcp` sits behind the same
  Caddy allowlist as everything else (only the owner's addresses reach it), token creation needs a fresh second factor once A12 exists,
  the unauthorized throttle keys on the forwarded client address (correct only with section 1's proxy trust; without it every caller is
  the socket and shares one bucket), and Caddy streams `/mcp` without buffering. If the owner prefers Auditus' line, A13 becomes
  "MCP returns 404 in server mode" (one switch, open decision O5).
- The `Origin` refusal stays: local MCP clients, `mcp-remote` and server-side agents send none [doc: MCP plan, unverified for claude.ai].
- **Third app:** if it runs on the same host it reaches Dictor through the public https origin with its own token (simplest, no second
  listener); a local socket for peers (like spec's `auditus-peer`) is a later option. Open decision O6.
- **Slice D (later): OAuth for claude.ai and ChatGPT.** What it takes: (1) protected-resource metadata and authorization-server
  metadata on the public origin; (2) dynamic client registration, rate-limited, with a cap on stored clients; (3) `/oauth/authorize`
  with the owner's session **and a fresh second factor**, a consent page naming the client and the fixed capability (create, list,
  read, revise; never release or send); (4) `/oauth/token` with PKCE S256, single-use codes, short lifetime; (5) the access token is a
  Dictor MCP token of kind `OAuth`, listed and revocable in the same tile; (6) Caddy routes for `/mcp`, `/oauth/`, `/.well-known/oauth-`;
  (7) **the allowlist must open these paths to the vendors' cloud addresses**, which is the first time Dictor is reachable from
  addresses the owner does not control: hence A12 (second factor) and the L7-style gate (section 9) are hard prerequisites.
  The exact requirements of the claude.ai and ChatGPT connectors (metadata fields, DCR vs. pre-registered client, refresh tokens) must be
  checked against the current MCP authorization spec and vendor docs **at build time** [unverified today]. Klacks.Api's implementation
  is the working reference; it becomes a CogiArt.Common request (section 11) rather than a third copy.

## 8. Privacy text, README, docs

- **Privacy page** (`/privacy`, de/en, checked sentence by sentence like the footer slice): mode-aware wording. Server mode adds: where the
  data lives (the owner's server, hoster and location named by configuration, e.g. Hetzner, Helsinki), that the operator is the owner
  himself, the sign-in log with client addresses (180 days), backups (encrypted, 14 days, fetched to the owner's PC), the
  `__Host-` cookie, that dictation audio goes from the PC to the server and to the Stt service on that server, not stored. Text that
  says "on your PC" becomes "on the computer where Dictor runs" or is split per mode. The UI gets the mode from a new field of
  `GET /api/instance/kind` (no secret in it).
- **Owner's legal step:** a data-processing agreement with the hoster is the owner's matter (Auditus runs on the same host, so it may
  already exist) [unverified].
- **README:** "Stand" row "Betrieb auf einem Server" → per slice; new section "Auf einem Server betreiben" pointing to
  `docs/deployment.md`; "Teile des Projekts" sentence "hört nur auf 127.0.0.1" becomes mode-aware.
- **docs/api.md:** cookie name per mode, Origin rule, setup with code, 429 per address, `api/instance/kind`, ping 404 in server mode,
  sign-in log route, MCP URL in server mode.
- **docs/HANDOFF.md:** a row per slice; close "No sign-in brake", "No session sweep", "private-network guard" items when done.
- **Help texts** (i18n de/en, Dictor's help page; spec 5.10 "Dictor weiss alles" applies by analogy): connect the shell to a server,
  setup link, second factor, what runs where.
- **DevKnowledge:** a `dictor/…` entry for server mode after slice A, reingested on each slice.

## 9. Guards, tests, security review

### 9.1 Guards that change

| Guard | Today | Change |
|---|---|---|
| `LocalBindingGuardTests` | repo configs loopback only; `UseUrls(`/`ListenAnyIP(` forbidden | repo configs stay loopback only (server config never lives in the repo); `ListenUnixSocket(` allowed in exactly one file (the binding setup); `Listen(`, `ListenAnyIP(`, `UseUrls(` stay forbidden |
| `StartRefusalTests` | loopback refusals | a matrix per mode: every server rule broken alone → refused with its sentence; a good server config starts; local mode unchanged |
| `AnonymousEndpointGuardTests` | session routes, ping | add `api/instance/kind`, setup-code routes; second factor routes when A12 lands |
| `OutboundHttpGuardTests` | allow-list | unchanged in A; the private-destination approval check (A11) touches the LLM client only |
| `ProcessStartGuardTests` | only soffice | unchanged |
| `DatabaseNameGuardTests` | `dictor*` | unchanged |
| new `ServerModeLocalPathGuardTests` | – | `Environment.SpecialFolder.LocalApplicationData` only inside the local-path resolvers, which the server mode never calls |
| new `ResetOwnerSqlGuardTests` | – | the reset SQL in one place (Auditus pattern) |

### 9.2 Tests per mode

`DictorApiFactory` gets a mode parameter. Server-mode tests: cookie name and `Secure`; foreign Origin on a write → 403, same-origin → passes, no Origin + header → passes;
`/mcp` with any Origin → 403 and without Origin + token → 200 (the two rules must not lock MCP out);
forwarded headers honoured only for a connection without remote IP (the test server must set `RemoteIpAddress` explicitly for the
negative case, because the in-memory test server may report none [unverified]); HSTS present; ping 404; setup without code 403, with
the code 200 once, then never again; brake per address and global, persistence across a factory restart; rate limiter 429; sweeper;
key ring protection refusal; path refusals; MCP token over the server-mode pipeline with the throttle keyed on the forwarded address.
Local-mode tests stay as they are and must stay green unchanged (the proof that local mode is untouched). Shell: `cargo test` for the
connect page parsing, the confirmation, origin-aware permission and window re-creation logic.

### 9.3 Security review checklist (after slice A, before any install)

1. No TCP listener in server mode; socket permissions 0660 group `dictor-proxy`.
2. Forwarded headers: only from the socket, one hop, Caddy overwrites; spoofed `X-Forwarded-For` from outside has no effect.
3. Host filtering, HSTS, `__Host-` cookie, Origin rule, CSRF on multipart and MCP routes.
4. Setup code: entropy, single use, not logged, brake, file mode, excluded from backup.
5. Brake: per address and global, cannot be used to lock out the owner for longer than intended; passkey path never closed by a password
   lock (when A12 exists).
6. Instance ping off; `api/instance/kind` reveals nothing beyond app and mode.
7. Key ring protected, fail closed; secrets never in logs; env file mode.
8. Private-destination approvals for the model URL (no blanket block of private addresses: owner rule).
9. Upload limits and timeouts behind Caddy; one conversion at a time; memory limit.
10. MCP over https: token scope unchanged, throttle per real address, no token on non-MCP routes.
11. Shell: https only for non-loopback, host-name confirmation, origin-aware mic grant, no IPC for remote pages.
12. Not checked in this plan: supply chain (`dotnet list package --vulnerable`, `npm audit`), LibreOffice with hostile documents (only
    Dictor's own files are converted today).

**Gate before the allowlist opens (like Auditus L7, open there too):** A12 done, review 0 critical, live sign-in with the second factor
from the shell and a browser, restore of a backup tested once.

## 10. Ordered task list

Slices A–C give a usable server with the shell as client behind the allowlist; D is later. Each task: tests first, both modes green.
`[Common]` = belongs in CogiArt.Common in the long run (section 11); copied from Auditus for now with an entry in
`docs/auditus-divergences.md`.

| # | Task | Main files (new or changed) | Depends |
|---|---|---|---|
| A1 | Deployment options + start check per mode | new `Presentation/Hosting/DeploymentOptions.cs`, `DeploymentStartCheck.cs`; `LocalBindingCheck.cs` (local branch), `Program.cs`, `StartRefusalTests.cs` `[Common]` | – |
| A2 | Unix-socket binding, guard update | new `Presentation/Hosting/ServerBindingSetup.cs`; `LocalBindingGuardTests.cs` | A1 |
| A3 | Proxy trust + forwarded headers + HSTS + AllowedHosts | new `Presentation/Hosting/ProxyTrustSetup.cs`; `Program.cs` `[Common]` | A2 |
| A4 | Origin rule in the request guard; canonical-host middleware local only | `RequestGuardMiddleware.cs`, `RequestGuardHeaders.cs`, `Program.cs` | A1 |
| A5 | Cookie per mode | `SessionCookie.cs`, `SessionAuthenticationSetup.cs` | A1 |
| A6 | Ping off in server mode; `GET api/instance/kind` | `InstanceController.cs`, `InstanceSecret` registration, `AnonymousEndpointGuardTests.cs`, `docs/api.md` | A1 |
| A7 | Explicit server paths; key ring with certificate, fail closed | `DataProtectionSetup.cs`, `FileStoreSettings.cs`, `LocalFileStore.cs`, `PreviewSettings.cs`, `UploadTempSetup.cs`, new `KeyRingProtectionCheck.cs` `[Common]` | A1 |
| A8 | Setup code + setup link (UI takes the fragment) | `SetupOwnerCommandHandler.cs`, `OwnerSetupInput.cs`, new `SetupCode.cs`; UI setup page | A1 |
| A9 | Persistent brake per address + global, rate limiter, sign-in log + tile | migration `SignInThrottleAndLog`; `LoginBrake.cs` (local stays), new `AuthThrottleRepository.cs`, `SessionRateLimitSetup.cs`; UI settings tile `[Common]` | A3 |
| A10 | Session and log sweeper | new `Infrastructure/Security/SignInSecuritySweeper.cs` | A9 |
| A11 | Private-network guard + owner approvals for the model URL (server mode): Auditus' connect-time callback (`PrivateNetworkBlockingConnectCallback`, `PrivateNetworkHostClassifier`: loopback, RFC1918, link-local, metadata, CGNAT, ULA, NAT64 …), table `approved_private_destination`, routes with fresh sign-in [Auditus code]; without it a model URL `http://127.0.0.1:5095` or the Auditus socket's neighbours are reachable from the settings page | `Infrastructure/Llm/*HttpClientSetup*`, `LlmBaseUrl.cs`, migration, settings UI | A1, A12 for the fresh-sign-in rule |
| A12 | Second factor: TOTP + passkeys + recovery codes, start refusal without one | many (copy of Auditus L4/L6) `[Common]` | A9 |
| A13 | MCP in server mode (or 404 per O5); throttle on the real address; settings tile shows the https URL | `Presentation/Mcp/*`, `McpUnauthorizedThrottle.cs`, UI token tile | A3, MCP slice done |
| A14 | Privacy, help, README, api.md, HANDOFF | UI i18n files, `README.md`, `docs/*` | A1–A13 |
| B1 | `deploy/` copied from Auditus and adapted | `deploy/server-setup.sh`, `build-release.sh`, `install-release.sh`, `deploy.ps1`, `dictor-setup-link`, `dictor-reset-owner`, `docs/deployment.md` | A |
| B2 | Caddy site, allowlist, timeouts tested with a delayed stub | `deploy/caddy/dictor.caddy` | B1 |
| B3 | systemd unit, sandbox, memory limit | `deploy/systemd/dictor-api.service` | B1 |
| B4 | PostgreSQL role, peer auth, CONNECT revokes | `deploy/server-setup.sh` | B1 |
| B5 | Stt client key for Dictor | `deploy/server-setup.sh` (key file entry), env file | B1 |
| B6 | LibreOffice + fonts on Linux; the 4 LibreOffice tests on the Linux runner | `deploy/server-setup.sh`, `LibreOfficePreviewConverter.cs` if needed | B1 |
| B7 | Backup + fetch (DB, files, key ring) | `deploy/backup/*`, `scripts/fetch-backup.ps1` | B1 |
| C1 | Shell "Server verbinden" page + `connect_server` command + confirmation | `CogiArt.Dictor.Shell/src-tauri/src/connect.rs` (new), `capabilities/connect.json`, local page, `tray.rs` | A6 |
| C2 | Re-create windows on a new origin | `settings.rs`, `bar_window.rs`, `text_window.rs` | C1 |
| C3 | Origin-aware mic grant | `permission.rs`, `lib.rs` | – |
| C4 | Reachability for https: today a raw `TcpStream` [code]; a TLS handshake + `GET api/instance/kind` needs an HTTPS client crate in the shell (decision at build time: e.g. `ureq` with rustls and the OS trust store [unverified]), or the shell keeps the TCP probe and leaves the certificate check to WebView2 and the `kind` check to the page load. Recommendation: keep it small, TCP probe + let the page load prove it, unless the red-circle message must distinguish "not Dictor" | `reachability.rs`, `Cargo.toml` | A6 |
| C5 | Download in WebView2 checked (and a handler if needed) | `text_window.rs` | – |
| C6 | Later: single instance, installer, `dictor://` deep link, Z16 code, device token, PC-folder fetch (E15) | shell + API | installer `[Common]` |
| D1 | Later: OAuth 2.1 for remote MCP clients | API + Caddy `[Common]` | A12, gate |

**Live tests only the owner (or a session with his explicit server permission) can do:**
1. DNS records at Hostpoint (A + AAAA for the chosen name).
2. Server install and the setup through the printed link (this plan forbids server logins for planning sessions).
3. Filling the Caddy allowlist with his addresses.
4. Pairing his real shell: typed address, confirmation, sign-in (password, then passkey or TOTP) inside `/w`.
5. Real dictation from the PC mic through the server (latency felt, transcript correct).
6. An order with an attachment over his uplink, preview, release, download of the `.docx` and `.xlsx` into his Downloads folder.
7. Claude Code on his PC against `https://<host>/mcp` with a token.
8. One backup fetch and a restore into a scratch database.
9. The shell from a non-allowlisted network (e.g. phone hotspot): 403 must show as the red circle with a clear message, not a broken page.
10. Switching the shell back to local mode (`http://127.0.0.1:5090`) and checking that local mode still works as today.

## 11. Shared code: CogiArt.Common requests for PC 2

Fact: CogiArt.Common today holds `Core`, `Preferences` and `Speech` on the API side [code: `common/CogiArt.Common/CogiArt.Common.Api`];
Auditus has not adopted it, and it holds **no** auth, session, cookie, passkey, pairing or OAuth code [doc: MCP plan section 4;
Auditus code]. Dictor therefore copies from Auditus now and lists every copy in
`docs/auditus-divergences.md`. Requests (to be written into the marketing/PC 2 hand-off by PC 1; PC 2 maintains CogiArt.Common):

1. **Server hardening kit:** deployment mode + fail-closed start check, Unix-socket binding, proxy trust only over the socket, public
   origin with Origin rule, HSTS, `__Host-` cookie naming, key ring protection check, explicit data paths. Same need in Auditus (already
   built there), Dictor and the third app.
2. **Owner sign-in kit:** setup link/code, persistent brake per address + global, rate limiter, sign-in log, sweeper, TOTP, passkeys,
   recovery codes, step-up policy, Linux owner reset. Today only in Auditus.
3. **Device pairing:** one-time code + link scheme + mandatory confirmation, device-code fallback, device tokens with narrow scopes.
   Auditus' channel-vault extension pairing (code 2×4 characters, about 40 bit, 10 min, single use, 5 wrong tries, keyed hash with an
   in-memory key; anonymous `POST /api/vault/device/pair` → device token bound to the extension origin) [Auditus code] and Dictor's Z16
   are the same flow; the third app will need it too. (Auditus' "linked devices" are WhatsApp/Signal accounts, not client pairing.)
4. **MCP access incl. OAuth 2.1:** token store, scheme, throttle, management routes and tile (already proposed in the MCP plan section
   4), plus the OAuth authorization server for remote connectors (Klacks.Api has one, Auditus reserves it, Dictor needs it in D1).
5. **Private-destination approvals** for outbound model URLs (Auditus pattern).

Deploy scripts are not a library item; a shared template folder is a later thought.

## 12. Open owner decisions (with recommendation)

| # | Question | Recommendation | Why |
|---|---|---|---|
| O1 | Where does the first server run? | **The Auditus host (Hetzner, Helsinki)** as spec E13 says, own user/DB role/key ring/Caddy site; never Klacks production, never the Hostinger build runner (it runs CI and the dev backend). Alternative: a small Hetzner VM of its own (more isolation, see spec tension S1, costs operation). | E13 is decided; shared Stt saves 1.45 GiB; same owner, so "one owner per server" holds. The RAM budget must be measured under load before acceptance (spec section 3). |
| O2 | Host name | `dictor.heribertgasparoli.ch` (spec, owner 2026-12-16) | The wildcard to Klacks production makes the explicit A + AAAA records at Hostpoint a must; **only the owner can set them**. Passkeys bind to the name: a later move to an own domain means re-registering them. |
| O3 | Password only behind the allowlist for the first weeks, or second factor before first install? | Install with the allowlist closed to all but the owner's addresses and password only (start warning), **build A12 before the allowlist ever opens** and before D1 | Auditus refused password-only in internet mode; the allowlist is the same gate Auditus used until its L7. **Price:** the shell works only from allowlisted addresses; a new home IP, a train, a hotel or the phone network gives 403 and a red circle until the owner edits the allowlist (or opens it after A12) |
| O4 | Copy Auditus' auth now or wait for CogiArt.Common? | Copy now with a divergence list; switch when Common has it | Server mode is blocked otherwise; Common has no auth area yet |
| O5 | MCP tokens over https in server mode (A13) or off like Auditus? | **On, behind the allowlist**, token creation with step-up once A12 exists | Dictor tokens cannot release or send and read only drafts; the owner wants MCP in server mode; the third app needs it |
| O6 | How does the third app reach Dictor? | Public https origin + its own token first; a local peer socket later if it runs on the same host | No second listener, same audited path |
| O7 | Shell pairing step 1 by typed address (C1) before Z16 link pairing (C6)? | Yes | Z16 needs an installer, a registered URL scheme and a single-instance guard, none of which exist |
| O8 | Server-side retention of filed files once the PC-folder fetch exists (E16 says "server deletes after confirmed arrival") | Keep E16; until C6 files stay on the server and the download is the only way | No change needed now; named so it is not forgotten |
| O9 | Docker for customer installs | Not now; native for the owner's host; a later customer variant follows Auditus' `company-server/` compose | One operating model for the owner's apps; the compose precedent exists |

## 13. What this plan does not do

No code, no deploy, no DNS change, no server login, no new GitHub repository, no tag. Nothing here was run or tested.
