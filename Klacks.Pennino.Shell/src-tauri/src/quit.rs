// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! Quits Pennino as a whole: the × badge of the circle and the tray menu "Beenden" both call `request`. Off the main thread it
//! asks the local server whether a writing round runs right now (`GET api/instance/busy`, loopback only; no answer counts as
//! not busy) and only then asks the owner once (a native yes/no box). Then it hides all windows, runs `scripts/stop-pennino.ps1`
//! hidden (stops the API from its pid file and Klacks.Stt only when the start script started it, never Distill's) and exits
//! the shell with the tray. The scripts folder comes from the environment variable `PENNINO_SCRIPTS_DIR` (set by the launcher)
//! or from a fixed place next to the shell exe (a debug build also looks above it); PowerShell is run by its absolute path.
//! Without either, or for a remote server, only the shell quits.
//! Drafts are stored by the server, so nothing is lost by quitting.

use crate::reachability::{needs_identity, PROBE_TIMEOUT};
use crate::settings::SettingsStore;
use std::io::{Read, Write};
use std::net::TcpStream;
use std::path::{Path, PathBuf};
use std::process::Command;
use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::Arc;
use std::thread;
use std::time::{Duration, Instant};
use tauri::{AppHandle, Manager};
use url::Url;

const BUSY_PATH: &str = "/api/instance/busy";
const BUSY_TRUE: &str = "\"busy\":true";
const STATUS_OK: &str = " 200 ";
const HEADER_END: &str = "\r\n\r\n";
const MAX_ANSWER_BYTES: u64 = 4096;
const SCRIPTS_DIR_VARIABLE: &str = "PENNINO_SCRIPTS_DIR";
const SCRIPTS_FOLDER: &str = "scripts";
const STOP_SCRIPT: &str = "stop-pennino.ps1";
const SHELL_FOLDER: &str = "Klacks.Pennino.Shell";
const TAURI_FOLDER: &str = "src-tauri";
const TARGET_FOLDER: &str = "target";
const PROGRAM_FILES_VARIABLE: &str = "ProgramFiles";
const SYSTEM_ROOT_VARIABLE: &str = "SystemRoot";
const PWSH_PARTS: [&str; 3] = ["PowerShell", "7", "pwsh.exe"];
const WINDOWS_POWERSHELL_PARTS: [&str; 4] = ["System32", "WindowsPowerShell", "v1.0", "powershell.exe"];
const POWERSHELL_ARGUMENTS: [&str; 6] = ["-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-WindowStyle", "Hidden"];
const FILE_ARGUMENT: &str = "-File";
const STOP_TIMEOUT: Duration = Duration::from_secs(30);
const STOP_POLL: Duration = Duration::from_millis(200);
const EXIT_CODE_OK: i32 = 0;
const CONFIRM_CAPTION: &str = "Pennino beenden";
const CONFIRM_TEXT: &str = "Pennino schreibt gerade an einem Entwurf. Beim Beenden bricht diese Runde ab.\n\nTrotzdem beenden?";

static QUITTING: AtomicBool = AtomicBool::new(false);

#[cfg(windows)]
mod win32 {
    use std::ffi::c_void;

    pub const MB_YESNO: u32 = 0x0000_0004;
    pub const MB_ICONQUESTION: u32 = 0x0000_0020;
    pub const MB_DEFBUTTON2: u32 = 0x0000_0100;
    pub const MB_SETFOREGROUND: u32 = 0x0001_0000;
    pub const MB_TOPMOST: u32 = 0x0004_0000;
    pub const IDYES: i32 = 6;
    pub const CREATE_NO_WINDOW: u32 = 0x0800_0000;

    #[link(name = "user32")]
    extern "system" {
        pub fn MessageBoxW(window: *mut c_void, text: *const u16, caption: *const u16, kind: u32) -> i32;
    }
}

/// Quits Pennino (shell, API, own Klacks.Stt); asks once first when a writing round runs. A second call while one runs is ignored.
pub fn request(app: &AppHandle) {
    if QUITTING.swap(true, Ordering::SeqCst) {
        return;
    }
    let app = app.clone();
    thread::spawn(move || {
        let server = app.state::<Arc<SettingsStore>>().server_url();
        if round_running(&server) && !confirm() {
            QUITTING.store(false, Ordering::SeqCst);
            return;
        }
        for window in app.webview_windows().values() {
            if let Err(error) = window.hide() {
                eprintln!("could not hide a window before quitting: {error}");
            }
        }
        if needs_identity(&server) {
            stop_local_server();
        }
        app.exit(EXIT_CODE_OK);
    });
}

/// True when the local server answers that a writing round runs; a remote server, an error or a late answer count as false.
fn round_running(server: &Url) -> bool {
    if !needs_identity(server) {
        return false;
    }
    let Ok(addresses) = server.socket_addrs(|| None) else { return false };
    addresses.iter().any(|address| {
        let Ok(mut stream) = TcpStream::connect_timeout(address, PROBE_TIMEOUT) else { return false };
        if stream.set_read_timeout(Some(PROBE_TIMEOUT)).is_err() || stream.set_write_timeout(Some(PROBE_TIMEOUT)).is_err() {
            return false;
        }
        let request = format!("GET {BUSY_PATH} HTTP/1.0\r\nHost: {address}\r\nAccept: application/json\r\n\r\n");
        if stream.write_all(request.as_bytes()).is_err() {
            return false;
        }
        let mut answer = Vec::new();
        stream.take(MAX_ANSWER_BYTES).read_to_end(&mut answer).is_ok() && answer_says_busy(&String::from_utf8_lossy(&answer))
    })
}

/// True only for a 200 answer whose JSON body says `"busy": true`.
pub fn answer_says_busy(answer: &str) -> bool {
    let Some((head, body)) = answer.split_once(HEADER_END) else { return false };
    let status_ok = head.lines().next().is_some_and(|line| line.contains(STATUS_OK));
    let compact: String = body.chars().filter(|character| !character.is_whitespace()).collect();
    status_ok && compact.contains(BUSY_TRUE)
}

/// The scripts folder: the environment variable when it holds the stop script, else one of the fixed places next to the exe
/// (`fixed_scripts_dir`). Only a debug build also walks the ancestors of the exe folder; a release build never looks there, so a
/// `C:\scripts` planted by someone else is never run.
pub fn find_scripts_dir(from_environment: Option<PathBuf>, exe: &Path) -> Option<PathBuf> {
    if let Some(folder) = from_environment.filter(|folder| folder.join(STOP_SCRIPT).is_file()) {
        return Some(folder);
    }
    fixed_scripts_dir(exe).or_else(|| ancestor_scripts_dir(exe))
}

/// The fixed places only: `<exe folder>\scripts`, or `<repo>\scripts` when the exe sits in the development layout
/// `<repo>\Klacks.Pennino.Shell\src-tauri\target\<profile>\`. The stop script must still lie under that root after links are
/// resolved (a junction pointing elsewhere is refused). The returned path is the plain one, not the `\\?\` form.
pub fn fixed_scripts_dir(exe: &Path) -> Option<PathBuf> {
    let exe_folder = exe.parent()?;
    let beside = exe_folder.join(SCRIPTS_FOLDER);
    if stop_script_lies_under(&beside, exe_folder) {
        return Some(beside);
    }
    let repository = development_repository(exe_folder)?;
    let scripts = repository.join(SCRIPTS_FOLDER);
    stop_script_lies_under(&scripts, &repository).then_some(scripts)
}

fn development_repository(exe_folder: &Path) -> Option<PathBuf> {
    let target = exe_folder.parent()?;
    let tauri = target.parent()?;
    let shell = tauri.parent()?;
    let named = |folder: &Path, name: &str| folder.file_name().is_some_and(|actual| actual.eq_ignore_ascii_case(name));
    if named(target, TARGET_FOLDER) && named(tauri, TAURI_FOLDER) && named(shell, SHELL_FOLDER) {
        shell.parent().map(Path::to_path_buf)
    } else {
        None
    }
}

fn stop_script_lies_under(scripts: &Path, root: &Path) -> bool {
    let (Ok(script), Ok(root)) = (scripts.join(STOP_SCRIPT).canonicalize(), root.canonicalize()) else { return false };
    script.is_file() && script.starts_with(root)
}

#[cfg(debug_assertions)]
fn ancestor_scripts_dir(exe: &Path) -> Option<PathBuf> {
    exe.ancestors().map(|folder| folder.join(SCRIPTS_FOLDER)).find(|folder| folder.join(STOP_SCRIPT).is_file())
}

#[cfg(not(debug_assertions))]
fn ancestor_scripts_dir(_exe: &Path) -> Option<PathBuf> {
    None
}

/// PowerShell by its absolute path: `%ProgramFiles%\PowerShell\7\pwsh.exe`, else Windows PowerShell under `%SystemRoot%`;
/// never a search of PATH or the working folder.
pub fn powershell_path() -> Option<PathBuf> {
    let under = |variable: &str, parts: &[&str]| {
        std::env::var_os(variable).map(|base| parts.iter().fold(PathBuf::from(base), |path, part| path.join(part)))
    };
    [under(PROGRAM_FILES_VARIABLE, &PWSH_PARTS), under(SYSTEM_ROOT_VARIABLE, &WINDOWS_POWERSHELL_PARTS)]
        .into_iter()
        .flatten()
        .find(|path| path.is_absolute() && path.is_file())
}

fn stop_local_server() {
    let exe = std::env::current_exe().unwrap_or_default();
    let Some(scripts) = find_scripts_dir(std::env::var_os(SCRIPTS_DIR_VARIABLE).map(PathBuf::from), &exe) else {
        eprintln!("{STOP_SCRIPT} not found; only the shell quits");
        return;
    };
    let Some(powershell) = powershell_path() else {
        eprintln!("PowerShell not found; only the shell quits");
        return;
    };
    let mut command = Command::new(powershell);
    command.args(POWERSHELL_ARGUMENTS).arg(FILE_ARGUMENT).arg(scripts.join(STOP_SCRIPT)).current_dir(&scripts);
    hide_console(&mut command);
    let mut child = match command.spawn() {
        Ok(child) => child,
        Err(error) => {
            eprintln!("could not run {STOP_SCRIPT}: {error}");
            return;
        }
    };
    let deadline = Instant::now() + STOP_TIMEOUT;
    while Instant::now() < deadline {
        match child.try_wait() {
            Ok(Some(_)) => return,
            Ok(None) => thread::sleep(STOP_POLL),
            Err(error) => {
                eprintln!("could not wait for {STOP_SCRIPT}: {error}");
                return;
            }
        }
    }
    eprintln!("{STOP_SCRIPT} did not finish within {} s", STOP_TIMEOUT.as_secs());
}

#[cfg(windows)]
fn hide_console(command: &mut Command) {
    use std::os::windows::process::CommandExt;
    command.creation_flags(win32::CREATE_NO_WINDOW);
}

#[cfg(not(windows))]
fn hide_console(_command: &mut Command) {}

#[cfg(windows)]
fn confirm() -> bool {
    use win32::*;
    let text: Vec<u16> = CONFIRM_TEXT.encode_utf16().chain(std::iter::once(0)).collect();
    let caption: Vec<u16> = CONFIRM_CAPTION.encode_utf16().chain(std::iter::once(0)).collect();
    let kind = MB_YESNO | MB_ICONQUESTION | MB_DEFBUTTON2 | MB_SETFOREGROUND | MB_TOPMOST;
    unsafe { MessageBoxW(std::ptr::null_mut(), text.as_ptr(), caption.as_ptr(), kind) == IDYES }
}

/// Other systems: the shell targets Windows; there is no question, Pennino quits.
#[cfg(not(windows))]
fn confirm() -> bool {
    true
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn only_a_200_answer_with_busy_true_is_busy() {
        assert!(answer_says_busy("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\n\r\n{\"busy\":true}"));
        assert!(answer_says_busy("HTTP/1.1 200 OK\r\n\r\n{ \"busy\" : true }"));
        assert!(!answer_says_busy("HTTP/1.1 200 OK\r\n\r\n{\"busy\":false}"));
        assert!(!answer_says_busy("HTTP/1.1 404 Not Found\r\n\r\n{\"busy\":true}"));
        assert!(!answer_says_busy("HTTP/1.1 200 OK\r\n{\"busy\":true}"));
        assert!(!answer_says_busy(""));
    }

    #[test]
    fn a_remote_server_is_never_asked_and_never_busy() {
        assert!(!round_running(&Url::parse("https://pennino.example.ch/").unwrap()));
    }

    #[test]
    fn a_closed_local_port_is_not_busy() {
        let port = {
            let listener = std::net::TcpListener::bind("127.0.0.1:0").unwrap();
            listener.local_addr().unwrap().port()
        };
        assert!(!round_running(&Url::parse(&format!("http://127.0.0.1:{port}/")).unwrap()));
    }

    #[test]
    fn the_scripts_folder_is_found_from_the_environment_or_above_the_exe() {
        let root = std::env::temp_dir().join(format!("pennino-shell-quit-test-{}", std::process::id()));
        let scripts = root.join(SCRIPTS_FOLDER);
        let exe_folder = root.join("Klacks.Pennino.Shell").join("src-tauri").join("target").join("debug");
        std::fs::create_dir_all(&scripts).unwrap();
        std::fs::create_dir_all(&exe_folder).unwrap();
        std::fs::write(scripts.join(STOP_SCRIPT), "").unwrap();
        let exe = exe_folder.join("pennino-shell.exe");

        assert_eq!(find_scripts_dir(None, &exe), Some(scripts.clone()));
        assert_eq!(find_scripts_dir(Some(root.join("missing")), &exe), Some(scripts.clone()));
        assert_eq!(find_scripts_dir(Some(scripts.clone()), Path::new("C:\\elsewhere\\pennino-shell.exe")), Some(scripts.clone()));
        assert_eq!(find_scripts_dir(None, Path::new("C:\\elsewhere\\pennino-shell.exe")), None);
        assert_eq!(fixed_scripts_dir(&exe), Some(scripts.clone()));
        std::fs::remove_dir_all(&root).unwrap();
    }

    #[test]
    fn a_scripts_folder_beside_the_exe_is_a_fixed_place() {
        let root = std::env::temp_dir().join(format!("pennino-shell-quit-beside-{}", std::process::id()));
        let scripts = root.join(SCRIPTS_FOLDER);
        std::fs::create_dir_all(&scripts).unwrap();
        std::fs::write(scripts.join(STOP_SCRIPT), "").unwrap();

        assert_eq!(fixed_scripts_dir(&root.join("pennino-shell.exe")), Some(scripts));
        std::fs::remove_dir_all(&root).unwrap();
    }

    #[test]
    fn a_scripts_folder_further_up_is_no_fixed_place() {
        let root = std::env::temp_dir().join(format!("pennino-shell-quit-ancestor-{}", std::process::id()));
        let scripts = root.join(SCRIPTS_FOLDER);
        let exe_folder = root.join("Programs").join("Pennino").join("bin");
        let wrong_layout = root.join("Other.Shell").join("src-tauri").join("target").join("debug");
        std::fs::create_dir_all(&scripts).unwrap();
        std::fs::create_dir_all(&exe_folder).unwrap();
        std::fs::create_dir_all(&wrong_layout).unwrap();
        std::fs::write(scripts.join(STOP_SCRIPT), "").unwrap();

        assert_eq!(fixed_scripts_dir(&exe_folder.join("pennino-shell.exe")), None);
        assert_eq!(fixed_scripts_dir(&wrong_layout.join("pennino-shell.exe")), None);
        assert_eq!(
            find_scripts_dir(None, &exe_folder.join("pennino-shell.exe")),
            if cfg!(debug_assertions) { Some(scripts.clone()) } else { None }
        );
        std::fs::remove_dir_all(&root).unwrap();
    }

    #[cfg(windows)]
    #[test]
    fn powershell_is_an_absolute_existing_file() {
        let path = powershell_path().expect("PowerShell 7 or Windows PowerShell is installed");
        assert!(path.is_absolute());
        assert!(path.is_file());
    }
}
