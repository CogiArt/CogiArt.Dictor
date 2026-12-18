# Windows installer: plan (2026-12-18)

Status: **plan, not started.** The design spec (super repo `docs/superpowers/specs/2026-12-16-pennino-design.md`, line 59) defers the
Windows installer; server mode lists it as slice C6 (`docs/plans/2026-12-17-server-mode.md`). This file collects what the installer
must do once it is built. Until then `scripts/start-pennino.ps1` sets up the speech service for development (see README, "Starten").

**Owner (2026-12-18):** "Es sollte doch so sein, dass die Sprachbibliotheken automatisch mit Pennino eingerichtet werden. Sonst macht
alles keinen Sinn." The local speech service is part of a Pennino installation, not a separate step for the person.

## Speech service (Klacks.Stt)

### Same as Distill's installer

Distill's Windows installer (`Klacks.Distill/deploy/windows`) is the template [read 2026-12-18]:

- The bundle carries `stt\Klacks.Stt.exe`, published framework-dependent for the target rid from Klacks.Stt at the tag
  `v<deploy/stt-version>`, which must be exactly the commit in `deploy/stt-commit` (a moved tag stops the build;
  `build-windows-bundle.ps1`). Pennino gets the same two pin files (`deploy/stt-version`, `deploy/stt-commit`) and the same check.
- Klacks.Stt runs as a Windows service (Distill: `KlacksDistillStt`, virtual account `NT SERVICE\<name>`) on `127.0.0.1:5095`,
  with `ASPNETCORE_URLS=http://127.0.0.1:5095`, `AllowedHosts=127.0.0.1;localhost`, `Stt__ModelDirectory=<DataRoot>\stt-models`
  (only the Stt account may write there), `Stt__NumThreads=2`, `Stt__IdleUnloadSeconds=300` (`Install-Distill.ps1`, section 7).
- Parakeet (`parakeet-tdt-0.6b-v3-int8`, about 466 MB, SHA-256 checked by Klacks.Stt) is installed by the installer or on the first
  start, never left to the person. The voice model (Supertonic) stays opt-in because of its licence consent.
- Pennino's API gets `Speech__LocalSttUrl=http://127.0.0.1:5095/`.

### Exactly one Klacks.Stt per PC

Each instance costs about 1.45 GiB RAM with a model loaded (measured on the Distill host, server-mode plan section 4). So:

- **Before installing**, the installer looks for a Klacks.Stt on this PC: a service `KlacksDistillStt` (or a later shared name),
  or anything that answers `GET http://127.0.0.1:5095/health` with 200.
- **One exists (e.g. Distill's):** Pennino uses it and installs no second instance. It points `Speech:LocalSttUrl` at it and uses
  **its own client key** (`Speech:ApiKey`), never the admin key of the other app. The client key goes into the service's
  `Stt:ClientKeyFile` (a hash per line, read again about once per second, so no restart; Klacks.Stt README "Several clients").
- **None exists:** Pennino installs its own service as above.
- **The same rule for Distill installed after Pennino:** Distill's setup must find Pennino's Stt and use it with a client key of
  its own instead of installing `KlacksDistillStt`.
- **Uninstall:** the app that installed the service removes it only when no other app still uses it (check the client key file or a
  shared registration), otherwise it removes only its own client key.

### Open points (must be settled before the installer is built)

- **Distill's Windows service has no key today:** `Install-Distill.ps1` sets neither `Stt__ApiKey` nor `Stt__ClientKeyFile`; the
  service is open on loopback. "Own client key" therefore needs a change on Distill's side first (admin key plus client key file,
  and the Distill API sending its key). Until then Pennino can use the open service without a key, which is no worse than today.
- **Distill's setup refuses a taken port:** `Test-DistillSetupPorts.ps1` reports 5095 as "in use" when any program other than
  Distill holds it. Installed after Pennino, Distill's setup would stop. Its check must accept a Klacks.Stt that answers `/health`
  and switch to the "use it" path.
- **Service name and ownership:** a neutral shared name (e.g. `KlacksStt`, which Klacks.Stt already uses as its default Windows
  service name) would make "who owns the service" independent of which app came first. To be decided together with Distill.
- **Versions:** two apps may pin different Stt versions. The service keeps the higher version; an app with a lower pin must not
  downgrade it. The API contract of Klacks.Stt has to stay backwards compatible for this to work.

### Unaffected

**Server mode** does not change: on the Distill host Pennino shares `distill-stt` with its own client key
(`docs/plans/2026-12-17-server-mode.md`, section 4).

## Start icon and quit (development stand-in, 2026-12-18)

Until the installer exists, `scripts/install-shortcuts.ps1` creates a per-user Start-menu entry and desktop icon "Pennino"
(`wscript.exe scripts\launch-pennino.vbs` → `launch-pennino.ps1`, no window: `start-pennino.ps1`, then `start-shell.ps1`, log in
`%LOCALAPPDATA%\Klacks.Pennino\logs\pennino-launch.log`, working folder `%LOCALAPPDATA%\Klacks.Pennino`). **The installer replaces this script**: it creates its own shortcuts to the installed shell, starts the API and
Klacks.Stt as services or by the shell, and removes the shortcuts on uninstall. VBScript is a Windows feature on demand that
Microsoft plans to remove, another reason not to ship the `.vbs`.

The shell's quit (× badge on the circle, tray "Beenden") runs `scripts/stop-pennino.ps1` hidden with PowerShell by its absolute path
(`%ProgramFiles%\PowerShell\7\pwsh.exe`, else Windows PowerShell under `%SystemRoot%`); the folder comes from `PENNINO_SCRIPTS_DIR`
or a fixed place next to the exe (`<exe>\scripts`, or `<repo>\scripts` in the development layout, checked to lie under that root
after links are resolved). Only a debug build also walks the ancestor folders of the exe (security review 2026-12-18: a planted
`C:\scripts` must never run). `stop-pennino.ps1` and `start-pennino.ps1` trust `.pennino.pid` only when it names a dotnet process
running `Klacks.Pennino.Api` (`scripts/pennino-api.ps1`); a reused process id is never stopped. An installed Pennino has no scripts folder: the installer must give the shell
its own way to stop what it owns (or leave the API and Stt to their services and quit only the shell).

**Script signing (security review 2026-12-18, must be done by the installer):** the development launcher and the shell's
quit run PowerShell with `-ExecutionPolicy Bypass` because the dev scripts are unsigned. The installer ships Authenticode-signed
scripts (same certificate as the binaries), drops `-ExecutionPolicy Bypass`, and installs the scripts folder under Program Files with
an ACL that lets only administrators write (users read and execute), so no user-writable script is ever run by the shell.

### Development (today)

`scripts/start-pennino.ps1` already follows the one-Stt rule: it uses any Klacks.Stt that answers on the configured loopback address
and otherwise builds and starts its own from `C:\SourceCode\Klacks.Stt` into `%LOCALAPPDATA%\Klacks.Pennino\stt`, installs Parakeet
once, and `stop-pennino.ps1` stops only that process.
