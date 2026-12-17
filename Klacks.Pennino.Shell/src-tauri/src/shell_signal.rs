// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! Reserved navigations every shell window with a remote page (the bar and the answer window) understands, besides the bar's
//! own signals (`bar_signal`). The page has no Tauri IPC; it navigates to a reserved same-origin path, the window cancels the
//! navigation and the shell acts. The paths are mirrored in the UI constants
//! `Klacks.Pennino.Ui/src/app/domain/constants/shell-signal.constants.ts` and must stay equal.
//! - `/__shell/mic-reset`: forget the microphone decision WebView2 stored for the server origin and reload the window
//!   (`mic_permission::reset`). Klacks.Common calls it from the microphone test after a refusal (KC_MIC_PERMISSION_RESET).
//! - `/__shell/mic-privacy`: open the Windows privacy settings of the microphone (`ms-settings:privacy-microphone`), for the
//!   case that Windows itself blocks desktop apps from the microphone.
//! The pages send these only when the marker global `__PENNINO_SHELL__` is set; the shell defines it with
//! `SHELL_MARKER_SCRIPT` before any page script runs, because in a plain browser the navigation would really happen.

use crate::server_url::is_allowed_navigation;
use url::Url;

pub const SHELL_MIC_RESET_PATH: &str = "/__shell/mic-reset";
pub const SHELL_MIC_PRIVACY_PATH: &str = "/__shell/mic-privacy";
pub const SHELL_MARKER_SCRIPT: &str = "Object.defineProperty(window, '__PENNINO_SHELL__', { value: true });";

#[derive(Debug, PartialEq, Eq, Clone, Copy)]
pub enum ShellSignal {
    MicReset,
    MicPrivacy,
}

/// The shell signal a navigation stands for, if any. Only targets on the server's origin (same scheme) count.
pub fn classify(server: &Url, target: &Url) -> Option<ShellSignal> {
    if !is_allowed_navigation(server, target) || target.scheme() != server.scheme() {
        return None;
    }
    match target.path() {
        SHELL_MIC_RESET_PATH => Some(ShellSignal::MicReset),
        SHELL_MIC_PRIVACY_PATH => Some(ShellSignal::MicPrivacy),
        _ => None,
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::server_url::default_server_url;

    fn url(raw: &str) -> Url {
        Url::parse(raw).unwrap()
    }

    #[test]
    fn reserved_paths_on_the_server_are_signals() {
        let server = default_server_url();
        assert_eq!(classify(&server, &url("http://127.0.0.1:5090/__shell/mic-reset")), Some(ShellSignal::MicReset));
        assert_eq!(classify(&server, &url("http://127.0.0.1:5090/__shell/mic-privacy")), Some(ShellSignal::MicPrivacy));
        assert_eq!(classify(&server, &url("http://127.0.0.1:5090/__shell/mic-reset?x=1")), Some(ShellSignal::MicReset));
    }

    #[test]
    fn other_paths_and_origins_are_no_signal() {
        let server = default_server_url();
        for raw in [
            "http://127.0.0.1:5090/",
            "http://127.0.0.1:5090/w",
            "http://127.0.0.1:5090/__shell/mic-reset/x",
            "http://127.0.0.1:5090/__shell/other",
            "http://127.0.0.1:5091/__shell/mic-reset",
            "https://evil.example/__shell/mic-privacy",
            "ms-settings:privacy-microphone",
            "file:///C:/__shell/mic-reset",
        ] {
            assert_eq!(classify(&server, &url(raw)), None, "{raw}");
        }
    }

    #[test]
    fn the_marker_script_defines_the_global_the_ui_reads() {
        assert!(SHELL_MARKER_SCRIPT.contains("'__PENNINO_SHELL__'"));
        assert!(SHELL_MARKER_SCRIPT.contains("value: true"));
    }
}
