// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! What the shell answers when a page in the bar or the answer window asks WebView2 for a permission: the microphone is
//! granted (dictation; the windows only ever show the configured server), everything else is denied, so WebView2 shows no
//! prompt of its own. WebView2 asks only for a new request; a decision it stored earlier for the origin (for example a
//! refusal from before dictation existed) wins until `mic_permission::reset` clears it.

use tauri::webview::{PermissionKind, PermissionResponse};

/// The answer to one permission request.
pub fn decide(kind: PermissionKind) -> PermissionResponse {
    match kind {
        PermissionKind::Microphone => PermissionResponse::Allow,
        _ => PermissionResponse::Deny,
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn grants_the_microphone() {
        assert!(matches!(decide(PermissionKind::Microphone), PermissionResponse::Allow));
    }

    #[test]
    fn denies_everything_else() {
        for kind in [
            PermissionKind::Camera,
            PermissionKind::Geolocation,
            PermissionKind::Notifications,
            PermissionKind::ClipboardRead,
            PermissionKind::DisplayCapture,
            PermissionKind::Midi,
            PermissionKind::Sensors,
            PermissionKind::LocalFonts,
            PermissionKind::WindowManagement,
            PermissionKind::Other,
        ] {
            assert!(matches!(decide(kind), PermissionResponse::Deny), "{kind:?}");
        }
    }
}
