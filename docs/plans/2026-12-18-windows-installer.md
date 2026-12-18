# Windows installer: plan (2026-12-18, rewritten for Atrium)

Status: **the API and shell side (section 2) is built (2026-12-18 night, tests green, never run as a real Windows service); the installer itself is not built.** Earlier versions of this file planned a shared
speech service named `KlacksStt` and an own PostgreSQL per app. Both are **obsolete**:

- The owner decided on **Atrium** (2026-12-18, binding): one PostgreSQL and one Klacks.Stt per machine, shared by Distill, Pennino and
  Regista, each app with its own database, its own restricted role and its own Stt client key. Spec: repo `HeribertG/Klacks.Atrium`,
  `docs/specs/2026-12-18-atrium-design.md` (status FINAL). Pennino installs neither a PostgreSQL nor a Klacks.Stt of its own.
- `KlacksStt` is taken: Klacks' office-PC installer registers a service of that name on port 5091 (Klacks.Api
  `deploy/native/windows/Install-Klacks.ps1`). Klacks is not part of Atrium and Atrium never touches it (spec §3, §4).
- Gap analysis this plan follows where Atrium does not replace it: repo `HeribertG/Klacks.Common`,
  `docs/proposals/2026-12-18-pennino-windows-installer-gaps.md` ("GAPS"). Atrium spec §12 lists which GAPS parts it supersedes
  (GAPS §3, §4, Q2, W12 and the Stt part of W6).

Owner (2026-12-18): "Es sollte doch so sein, dass die Sprachbibliotheken automatisch mit Pennino eingerichtet werden. Sonst macht alles
keinen Sinn." With Atrium this holds: Pennino's setup runs `atrium ensure` (installs Atrium the first time, including both speech
models, spec O9), then `atrium register-app`.

## 1. What Pennino's setup does (Atrium spec §8.6, §8.12)

1. `atrium ensure --payload <bundled atrium-payload-<rid>> --language <setup language>`: installs or updates `AtriumPostgres` and
   `AtriumSpeech`, never downgrades (exit 0 with a note), exit 7 on a foreign listener on Atrium's recorded port.
2. Pennino's own Windows service `KlacksPennino` (virtual account `NT SERVICE\KlacksPennino`) with the API from
   `C:\Program Files\KlacksPennino`, data in `C:\ProgramData\KlacksPennino`.
3. `atrium register-app --app pennino --service-account "NT SERVICE\KlacksPennino" --service-name KlacksPennino
   --secrets-out C:\ProgramData\KlacksPennino\secrets --models parakeet-tdt-0.6b-v3,<ribbon> --keyring-dir
   C:\ProgramData\KlacksPennino\data\keyring --keyring-cert <pfx> --keyring-cert-password <file> --app-version <v>`. Atrium creates the
   database `pennino` and the role `pennino` (`NOSUPERUSER NOCREATEDB NOCREATEROLE`), the Stt client key line and the registry entry,
   and writes only Pennino's own credentials as one file per setting into the secrets folder.
4. Uninstall: `atrium unregister-app --app pennino [--delete-data]`; Atrium removes itself with the last app (spec §8.7).

## 2. Contract between the setup and the API (built; details in `docs/api.md`, "Hosting and installation settings")

| Setting | Where it comes from | Effect when not set (development) |
|---|---|---|
| Environment `PENNINO_SECRETS_DIRECTORY` = `C:\ProgramData\KlacksPennino\secrets` | set on the service by the setup | no secrets folder; appsettings and environment only |
| `ConnectionStrings__Default` (file in the secrets folder) | Atrium `register-app` | `appsettings.Development.json` (`localhost:5434/pennino`) |
| `Speech__LocalSttUrl`, `Speech__ApiKey` (files) | Atrium `register-app` (AtriumSpeech, first port 5575) | `appsettings.json` (`http://127.0.0.1:5095/`, no key) |
| `Pennino__DataRoot` = `C:\ProgramData\KlacksPennino\data` | setup (environment or a file in the secrets folder) | `%LOCALAPPDATA%\Klacks.Pennino` |
| `Security__KeyRingCertificatePath` = PFX in `C:\ProgramData\KlacksPennino\config`, `Security__KeyRingCertificatePassword` (file) | setup creates the certificate (as Distill's `DistillInstallCommon.ps1`) | DPAPI for the current user |
| `Urls` | `appsettings.json` (`http://127.0.0.1:5090`) | same |

- A secrets-folder file wins over the environment and over appsettings; a trailing line break of a file is removed; a named folder
  that does not exist stops the start. The database name must still start with `pennino` (Atrium's default database name is the app
  id, so `pennino`).
- Six storage places follow `Pennino:DataRoot` (subfolders `keyring`, `instance-secret`, `files`, `upload-temp`, `lo-profile`,
  `preview-work`); a specific setting (`Security:KeyRingPath`, `Security:InstanceSecretPath`, `Files:Root`, `Files:UploadTempRoot`,
  `Preview:ProfilePath`, `Preview:WorkPath`) still wins. LibreOffice's work folders live in `preview-work` (moved from
  `Path.GetTempPath()` on 2026-12-19), leftovers older than one hour are swept. The sweep runs as the service account; it is only
  safe while nobody else can write to `preview-work` (a swapped-in junction between check and delete would be followed), so the
  `data` ACLs below are a must for it too.
- **As a Windows service the API refuses to start** without an absolute `Pennino:DataRoot`, without a key ring certificate, or with a
  relative path or secrets folder (also `Preview:SofficePath`): under `NT SERVICE\KlacksPennino` the `%LOCALAPPDATA%` defaults would land silently in the service
  profile, DPAPI for the current user would bind every stored secret to that profile, and the working folder is `C:\Windows\System32`.
- **Health:** anonymous `GET`/`HEAD http://127.0.0.1:5090/health`, 200 `Healthy` or 503 `Unhealthy`, nothing else; the database answer is
  reused for 2 seconds. Ask `127.0.0.1`, not `localhost` (308 to the canonical address).
- **Shell:** when the service `KlacksPennino` exists, the shell accepts the server on the loopback port only when every listener on that
  port belongs to the service's running process (no secret file needed; a stopped service counts as unreachable, the secret file is
  never consulted then). Without the service, the development check (instance secret, HMAC proof) stays as it was.

**Musts for the setup from the security review 2026-12-18 (night):**

- ACLs: `C:\ProgramData\KlacksPennino\{data,secrets,config}` only for SYSTEM, Administrators and `NT SERVICE\KlacksPennino` (no
  inherited `Users` rights from ProgramData), set before any secret or the PFX is written. The API does not check ACLs itself.
- The certificate password only as the file `Security__KeyRingCertificatePassword` in the secrets folder, never in `appsettings.json`
  or in the service's environment (registry, readable beyond administrators).
- The service's security descriptor must keep `SERVICE_QUERY_STATUS` for interactive users, otherwise the shell cannot read the
  service's process id and treats Pennino as unreachable (fail closed).
- Not handled by the API: UNC paths are accepted as "absolute"; LibreOffice's work folders are below the data root (`preview-work`) since
  2026-12-19, but LibreOffice itself may still write temporary files to `Path.GetTempPath()` of the service account (for a virtual
  account below its own profile, for LocalSystem `C:\Windows\Temp`); the setup must not run the API as
  LocalSystem.

## 3. Still open for the installer (not built)

From GAPS, still valid under Atrium:

- Bundle build per RID (framework-dependent API, Angular UI into `wwwroot`, Tauri shell exe built with `tauri build --no-bundle`), PE
  machine gate, .NET runtime pin, `vc_redist`, Inno script (admin, x64/arm64, exit codes, data kept unless asked), CI gate with a leg
  "Distill installed" (GAPS §1, W5, W7, W8). The Atrium payload replaces the PostgreSQL payload and the Stt pin files of GAPS §1.
- WebView2 check (bootstrapper in the web flavour, standalone in the store flavour), per-user autostart, single-instance guard,
  release shell without the scripts folder (GAPS §2.1).
- LibreOffice: offer, not bundle; `Preview:SofficePath` written by the setup when it lives elsewhere; soffice headless under the
  virtual account needs a gate test (GAPS §2.4).
- Owner protection on a shared PC (setup code) depends on Pennino's switch to the library's Auth area (GAPS §0.5, §2.5).
- The recovery-key notice of Atrium (spec F2): Pennino's shell starts `atrium-keyhelper.exe` when the registry says
  `recoveryKey.state = "missing"`.
- Backups are Atrium's (nightly, per app, spec §8.8/§8.10); the "restore" button needs Klacks.Common `Atrium/` (spec W7, W11), not yet
  there. Pennino's key ring folder and certificate go into Atrium's backup via `--keyring-dir` / `--keyring-cert`.
- Moving the owner's development data: dump `localhost:5434/pennino`, restore into Atrium's `pennino`, copy
  `%LOCALAPPDATA%\Klacks.Pennino\files`; provider keys are entered again (fresh key ring, GAPS §2.3). A script, not product code.
- Speech under Atrium: apps get no `InstallKey`; the library must offer only installed models in Atrium mode (spec §8.9, W11).

## 4. Start icon and quit (development stand-in, 2026-12-18)

Until the installer exists, `scripts/install-shortcuts.ps1` creates a per-user Start-menu entry and desktop icon "Pennino"
(`wscript.exe scripts\launch-pennino.vbs` → `launch-pennino.ps1`, no window: `start-pennino.ps1`, then `start-shell.ps1`, log in
`%LOCALAPPDATA%\Klacks.Pennino\logs\pennino-launch.log`, working folder `%LOCALAPPDATA%\Klacks.Pennino`). **The installer replaces this
script**: it creates its own shortcut to the installed shell, the API and Atrium run as services, and the shortcut goes on uninstall.
VBScript is a Windows feature on demand that Microsoft plans to remove, another reason not to ship the `.vbs`.

The shell's quit (× badge on the circle, tray "Beenden") runs `scripts/stop-pennino.ps1` hidden with PowerShell by its absolute path
(`%ProgramFiles%\PowerShell\7\pwsh.exe`, else Windows PowerShell under `%SystemRoot%`); the folder comes from `PENNINO_SCRIPTS_DIR`
or a fixed place next to the exe (`<exe>\scripts`, or `<repo>\scripts` in the development layout, checked to lie under that root
after links are resolved). Only a debug build also walks the ancestor folders of the exe (security review 2026-12-18: a planted
`C:\scripts` must never run). `stop-pennino.ps1` and `start-pennino.ps1` trust `.pennino.pid` only when it names a dotnet process
running `Klacks.Pennino.Api` (`scripts/pennino-api.ps1`); a reused process id is never stopped. **An installed Pennino ships no scripts
folder**: `quit.rs` then quits only the shell, and the API and Atrium keep running as services (other users, MCP clients; GAPS §2.1).
The signed-scripts item of the security review 2026-12-18 therefore only applies if a release ever ships scripts: then
Authenticode-signed, no `-ExecutionPolicy Bypass`, folder under Program Files writable only by administrators.

### Development (today, unchanged)

`scripts/start-pennino.ps1` follows the one-Stt rule for development: it uses any Klacks.Stt that answers on the configured loopback
address (Distill's `KlacksDistillStt` on 5095, later `AtriumSpeech`) and otherwise builds and starts its own from
`C:\SourceCode\Klacks.Stt` into `%LOCALAPPDATA%\Klacks.Pennino\stt`, installs Parakeet once, and `stop-pennino.ps1` stops only that
process. Atrium's `dev-provision --app pennino` (spec §8.14) can later replace the hand-made `pennino` database on 5434.
