# Windows installer: plan (2026-12-18, rewritten for Atrium)

Status: **the API and shell side (section 2) is built (2026-12-18 night, tests green, never run as a real Windows service); the installer itself is not built.** Earlier versions of this file planned a shared
speech service named `KlacksStt` and an own PostgreSQL per app. Both are **obsolete**:

- The owner decided on **Atrium** (2026-12-18, binding): one PostgreSQL and one Klacks.Stt per machine, shared by Auditus, Dictor and
  Ratio, each app with its own database, its own restricted role and its own Stt client key. Spec: repo `CogiArt/CogiArt.Atrium`,
  `docs/specs/2026-12-18-atrium-design.md` (status FINAL). Dictor installs neither a PostgreSQL nor a Klacks.Stt of its own.
- `KlacksStt` is taken: Klacks' office-PC installer registers a service of that name on port 5091 (Klacks.Api
  `deploy/native/windows/Install-Klacks.ps1`). Klacks is not part of Atrium and Atrium never touches it (spec §3, §4).
- Gap analysis this plan follows where Atrium does not replace it: repo `CogiArt/CogiArt.Common`,
  `docs/proposals/2026-12-18-dictor-windows-installer-gaps.md` ("GAPS"). Atrium spec §12 lists which GAPS parts it supersedes
  (GAPS §3, §4, Q2, W12 and the Stt part of W6).

Owner (2026-12-18): "Es sollte doch so sein, dass die Sprachbibliotheken automatisch mit Dictor eingerichtet werden. Sonst macht alles
keinen Sinn." With Atrium this holds: Dictor's setup runs `atrium ensure` (installs Atrium the first time, including both speech
models, spec O9), then `atrium register-app`.

## 1. What Dictor's setup does (Atrium spec §8.6, §8.12)

1. `atrium ensure --payload <bundled atrium-payload-<rid>> --language <setup language>`: installs or updates `AtriumPostgres` and
   `AtriumSpeech`, never downgrades (exit 0 with a note), exit 7 on a foreign listener on Atrium's recorded port.
2. Dictor's own Windows service `CogiArtDictor` (virtual account `NT SERVICE\CogiArtDictor`) with the API from
   `C:\Program Files\CogiArtDictor`, data in `C:\ProgramData\CogiArtDictor`.
3. `atrium register-app --app dictor --service-account "NT SERVICE\CogiArtDictor" --service-name CogiArtDictor
   --secrets-out C:\ProgramData\CogiArtDictor\secrets --models parakeet-tdt-0.6b-v3,<ribbon> --keyring-dir
   C:\ProgramData\CogiArtDictor\data\keyring --keyring-cert <pfx> --keyring-cert-password <file> --app-version <v>`. Atrium creates the
   database `dictor` and the role `dictor` (`NOSUPERUSER NOCREATEDB NOCREATEROLE`), the Stt client key line and the registry entry,
   and writes only Dictor's own credentials as one file per setting into the secrets folder.
4. Uninstall: `atrium unregister-app --app dictor [--delete-data]`; Atrium removes itself with the last app (spec §8.7).

## 2. Contract between the setup and the API (built; details in `docs/api.md`, "Hosting and installation settings")

| Setting | Where it comes from | Effect when not set (development) |
|---|---|---|
| Environment `DICTOR_SECRETS_DIRECTORY` = `C:\ProgramData\CogiArtDictor\secrets` | set on the service by the setup | no secrets folder; appsettings and environment only |
| `ConnectionStrings__Default` (file in the secrets folder) | Atrium `register-app` | `appsettings.Development.json` (`localhost:5434/dictor`) |
| `Speech__LocalSttUrl`, `Speech__ApiKey` (files) | Atrium `register-app` (AtriumSpeech, first port 5575) | `appsettings.json` (`http://127.0.0.1:5095/`, no key) |
| `Dictor__DataRoot` = `C:\ProgramData\CogiArtDictor\data` | setup (environment or a file in the secrets folder) | `%LOCALAPPDATA%\CogiArt.Dictor` |
| `Security__KeyRingCertificatePath` = PFX in `C:\ProgramData\CogiArtDictor\config`, `Security__KeyRingCertificatePassword` (file) | setup creates the certificate (as Auditus' `AuditusInstallCommon.ps1`) | DPAPI for the current user |
| `Urls` | `appsettings.json` (`http://127.0.0.1:5090`) | same |

- A secrets-folder file wins over the environment and over appsettings; a trailing line break of a file is removed; a named folder
  that does not exist stops the start. The database name must still start with `dictor` (Atrium's default database name is the app
  id, so `dictor`).
- Six storage places follow `Dictor:DataRoot` (subfolders `keyring`, `instance-secret`, `files`, `upload-temp`, `lo-profile`,
  `preview-work`); a specific setting (`Security:KeyRingPath`, `Security:InstanceSecretPath`, `Files:Root`, `Files:UploadTempRoot`,
  `Preview:ProfilePath`, `Preview:WorkPath`) still wins. LibreOffice's work folders live in `preview-work` (moved from
  `Path.GetTempPath()` on 2026-12-19), leftovers older than one hour are swept. The sweep runs as the service account; it is only
  safe while nobody else can write to `preview-work` (a swapped-in junction between check and delete would be followed), so the
  `data` ACLs below are a must for it too.
- **As a Windows service the API refuses to start** without an absolute `Dictor:DataRoot`, without a key ring certificate, or with a
  relative path or secrets folder (also `Preview:SofficePath`): under `NT SERVICE\CogiArtDictor` the `%LOCALAPPDATA%` defaults would land silently in the service
  profile, DPAPI for the current user would bind every stored secret to that profile, and the working folder is `C:\Windows\System32`.
- **Health:** anonymous `GET`/`HEAD http://127.0.0.1:5090/health`, 200 `Healthy` or 503 `Unhealthy`, nothing else; the database answer is
  reused for 2 seconds. Ask `127.0.0.1`, not `localhost` (308 to the canonical address).
- **Shell:** when the service `CogiArtDictor` exists, the shell accepts the server on the loopback port only when every listener on that
  port belongs to the service's running process (no secret file needed; a stopped service counts as unreachable, the secret file is
  never consulted then). Without the service, the development check (instance secret, HMAC proof) stays as it was.

**Musts for the setup from the security review 2026-12-18 (night):**

- ACLs: `C:\ProgramData\CogiArtDictor\{data,secrets,config}` only for SYSTEM, Administrators and `NT SERVICE\CogiArtDictor` (no
  inherited `Users` rights from ProgramData), set before any secret or the PFX is written. The API does not check ACLs itself.
- The certificate password only as the file `Security__KeyRingCertificatePassword` in the secrets folder, never in `appsettings.json`
  or in the service's environment (registry, readable beyond administrators).
- The service's security descriptor must keep `SERVICE_QUERY_STATUS` for interactive users, otherwise the shell cannot read the
  service's process id and treats Dictor as unreachable (fail closed).
- Not handled by the API: UNC paths are accepted as "absolute"; LibreOffice's work folders are below the data root (`preview-work`) since
  2026-12-19, but LibreOffice itself may still write temporary files to `Path.GetTempPath()` of the service account (for a virtual
  account below its own profile, for LocalSystem `C:\Windows\Temp`); the setup must not run the API as
  LocalSystem.

## 3. Still open for the installer (not built)

From GAPS, still valid under Atrium:

- Bundle build per RID (framework-dependent API, Angular UI into `wwwroot`, Tauri shell exe built with `tauri build --no-bundle`), PE
  machine gate, .NET runtime pin, `vc_redist`, Inno script (admin, x64/arm64, exit codes, data kept unless asked), CI gate with a leg
  "Auditus installed" (GAPS §1, W5, W7, W8). The Atrium payload replaces the PostgreSQL payload and the Stt pin files of GAPS §1.
- WebView2 check (bootstrapper in the web flavour, standalone in the store flavour), per-user autostart, single-instance guard,
  release shell without the scripts folder (GAPS §2.1).
- LibreOffice: offer, not bundle; `Preview:SofficePath` written by the setup when it lives elsewhere; soffice headless under the
  virtual account needs a gate test (GAPS §2.4).
- Owner protection on a shared PC (setup code) depends on Dictor's switch to the library's Auth area (GAPS §0.5, §2.5).
- The recovery-key notice of Atrium (spec F2): Dictor's shell starts `atrium-keyhelper.exe` when the registry says
  `recoveryKey.state = "missing"`.
- Backups are Atrium's (nightly, per app, spec §8.8/§8.10); the "restore" button needs CogiArt.Common `Atrium/` (spec W7, W11), not yet
  there. Dictor's key ring folder and certificate go into Atrium's backup via `--keyring-dir` / `--keyring-cert`.
- Moving the owner's development data: dump `localhost:5434/dictor`, restore into Atrium's `dictor`, copy
  `%LOCALAPPDATA%\CogiArt.Dictor\files`; provider keys are entered again (fresh key ring, GAPS §2.3). A script, not product code.
- Speech under Atrium: apps get no `InstallKey`; the library must offer only installed models in Atrium mode (spec §8.9, W11).

## 4. Start icon and quit (development stand-in, 2026-12-18)

Until the installer exists, `scripts/install-shortcuts.ps1` creates a per-user Start-menu entry and desktop icon "Dictor"
(`wscript.exe scripts\launch-dictor.vbs` → `launch-dictor.ps1`, no window: `start-dictor.ps1`, then `start-shell.ps1`, log in
`%LOCALAPPDATA%\CogiArt.Dictor\logs\dictor-launch.log`, working folder `%LOCALAPPDATA%\CogiArt.Dictor`). **The installer replaces this
script**: it creates its own shortcut to the installed shell, the API and Atrium run as services, and the shortcut goes on uninstall.
VBScript is a Windows feature on demand that Microsoft plans to remove, another reason not to ship the `.vbs`.

The shell's quit (× badge on the circle, tray "Beenden") runs `scripts/stop-dictor.ps1` hidden with PowerShell by its absolute path
(`%ProgramFiles%\PowerShell\7\pwsh.exe`, else Windows PowerShell under `%SystemRoot%`); the folder comes from `DICTOR_SCRIPTS_DIR`
or a fixed place next to the exe (`<exe>\scripts`, or `<repo>\scripts` in the development layout, checked to lie under that root
after links are resolved). Only a debug build also walks the ancestor folders of the exe (security review 2026-12-18: a planted
`C:\scripts` must never run). `stop-dictor.ps1` and `start-dictor.ps1` trust `.dictor.pid` only when it names a dotnet process
running `CogiArt.Dictor.Api` (`scripts/dictor-api.ps1`); a reused process id is never stopped. **An installed Dictor ships no scripts
folder**: `quit.rs` then quits only the shell, and the API and Atrium keep running as services (other users, MCP clients; GAPS §2.1).
The signed-scripts item of the security review 2026-12-18 therefore only applies if a release ever ships scripts: then
Authenticode-signed, no `-ExecutionPolicy Bypass`, folder under Program Files writable only by administrators.

### Development (today, unchanged)

`scripts/start-dictor.ps1` follows the one-Stt rule for development: it uses any Klacks.Stt that answers on the configured loopback
address (Auditus' `CogiArtAuditusStt` on 5095, later `AtriumSpeech`) and otherwise builds and starts its own from
`C:\SourceCode\Klacks.Stt` into `%LOCALAPPDATA%\CogiArt.Dictor\stt`, installs Parakeet once, and `stop-dictor.ps1` stops only that
process. Atrium's `dev-provision --app dictor` (spec §8.14) can later replace the hand-made `dictor` database on 5434.
