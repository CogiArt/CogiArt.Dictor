// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! How the remote input bar page (`/bar`, no Tauri IPC) talks to the shell: it navigates to a reserved same-origin path,
//! the shell cancels that navigation in `on_navigation` and acts. The paths are mirrored in the UI constants
//! `Klacks.Pennino.Ui/src/app/domain/constants/bar-signal.constants.ts` and must stay equal.
//! - `/bar/__close`: fold the bar, the chat panel and the text window back into the circle (the close button).
//! - `/bar/__escape`: Escape in the bar; hides the chat panel when it is visible, else folds like `/bar/__close`.
//! - `/bar/__sent?orderId=<uuid>`: an order was created or answered; show the chat panel docked to the bar.
//! - `/bar/__login`: the owner is not signed in; show the text window on the sign-in page.
//! - `/bar/__toggle-answer`: show or hide the chat panel (the speech-bubbles command).
//! - `/bar/__settings`: open the settings page in the answer window above the bar (the gear command).
//! - `/bar/__drag`: the primary button went down on the grip; the shell starts the system move loop of the bar window while
//!   the button is still held (`native_drag`). The bar page has no Tauri IPC at all, not even for dragging.
//! - `/bar/__ready`: the bar page has started (sent only when loaded by the shell, marked by `?shell=1`); until then the shell
//!   keeps the bar hidden, so a failed load (server down) never shows a browser error page without a way out.

use crate::server_url::is_allowed_navigation;
use url::Url;

pub const BAR_PATH: &str = "/bar";
pub const BAR_CLOSE_PATH: &str = "/bar/__close";
pub const BAR_ESCAPE_PATH: &str = "/bar/__escape";
pub const BAR_SENT_PATH: &str = "/bar/__sent";
pub const BAR_LOGIN_PATH: &str = "/bar/__login";
pub const BAR_TOGGLE_ANSWER_PATH: &str = "/bar/__toggle-answer";
pub const BAR_SETTINGS_PATH: &str = "/bar/__settings";
pub const BAR_READY_PATH: &str = "/bar/__ready";
pub const BAR_DRAG_PATH: &str = "/bar/__drag";
pub const BAR_SHELL_PARAMETER: &str = "shell";
pub const BAR_SHELL_VALUE: &str = "1";
pub const BAR_ORDER_PARAMETER: &str = "orderId";
const UUID_LENGTH: usize = 36;
const UUID_HYPHEN_POSITIONS: [usize; 4] = [8, 13, 18, 23];
const HYPHEN: char = '-';

#[derive(Debug, PartialEq, Eq)]
pub enum BarSignal {
    Close,
    Escape,
    Sent(String),
    Login,
    ToggleAnswer,
    Settings,
    Ready,
    Drag,
}

#[derive(Debug, PartialEq, Eq)]
pub enum BarNavigation {
    /// The bar page itself may load.
    Allow,
    /// A reserved path: cancel the navigation and act.
    Signal(BarSignal),
    /// Anything else stays blocked; the bar never leaves `/bar`.
    Deny,
}

/// Decides what a navigation of the bar window means. Only targets on the server's origin count.
pub fn classify(server: &Url, target: &Url) -> BarNavigation {
    if !is_allowed_navigation(server, target) || target.scheme() != server.scheme() {
        return BarNavigation::Deny;
    }
    match target.path() {
        BAR_PATH => BarNavigation::Allow,
        BAR_CLOSE_PATH => BarNavigation::Signal(BarSignal::Close),
        BAR_ESCAPE_PATH => BarNavigation::Signal(BarSignal::Escape),
        BAR_LOGIN_PATH => BarNavigation::Signal(BarSignal::Login),
        BAR_TOGGLE_ANSWER_PATH => BarNavigation::Signal(BarSignal::ToggleAnswer),
        BAR_SETTINGS_PATH => BarNavigation::Signal(BarSignal::Settings),
        BAR_READY_PATH => BarNavigation::Signal(BarSignal::Ready),
        BAR_DRAG_PATH => BarNavigation::Signal(BarSignal::Drag),
        BAR_SENT_PATH => match uuid_parameter(target, BAR_ORDER_PARAMETER) {
            Some(id) => BarNavigation::Signal(BarSignal::Sent(id)),
            None => BarNavigation::Deny,
        },
        _ => BarNavigation::Deny,
    }
}

/// The value of a query parameter that occurs exactly once and is a UUID, in lower case; None otherwise.
pub(crate) fn uuid_parameter(target: &Url, parameter: &str) -> Option<String> {
    let mut values = target.query_pairs().filter(|(key, _)| key == parameter).map(|(_, value)| value.into_owned());
    let id = values.next()?;
    if values.next().is_some() || !is_uuid(&id) {
        return None;
    }
    Some(id.to_ascii_lowercase())
}

/// True for the 36-character hyphenated form of a UUID (any case).
pub(crate) fn is_uuid(value: &str) -> bool {
    value.len() == UUID_LENGTH
        && value.chars().enumerate().all(|(index, character)| {
            if UUID_HYPHEN_POSITIONS.contains(&index) {
                character == HYPHEN
            } else {
                character.is_ascii_hexdigit()
            }
        })
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::server_url::default_server_url;

    const ID: &str = "0b6e11aa-22bb-43cc-84dd-55ee66ff7788";

    fn url(raw: &str) -> Url {
        Url::parse(raw).unwrap()
    }

    #[test]
    fn a_dropped_file_never_opens_in_the_bar() {
        let server = default_server_url();
        assert_eq!(classify(&server, &url("file:///C:/Users/owner/offerte.docx")), BarNavigation::Deny);
    }

    #[test]
    fn bar_page_is_allowed_with_or_without_query() {
        let server = default_server_url();
        assert_eq!(classify(&server, &url("http://127.0.0.1:5090/bar")), BarNavigation::Allow);
        assert_eq!(classify(&server, &url("http://127.0.0.1:5090/bar?x=1")), BarNavigation::Allow);
    }

    #[test]
    fn reserved_paths_become_signals() {
        let server = default_server_url();
        assert_eq!(classify(&server, &url("http://127.0.0.1:5090/bar/__close")), BarNavigation::Signal(BarSignal::Close));
        assert_eq!(classify(&server, &url("http://127.0.0.1:5090/bar/__escape")), BarNavigation::Signal(BarSignal::Escape));
        assert_eq!(classify(&server, &url("http://127.0.0.1:5090/bar/__login")), BarNavigation::Signal(BarSignal::Login));
        assert_eq!(
            classify(&server, &url("http://127.0.0.1:5090/bar/__toggle-answer")),
            BarNavigation::Signal(BarSignal::ToggleAnswer)
        );
        assert_eq!(classify(&server, &url("http://127.0.0.1:5090/bar/__settings")), BarNavigation::Signal(BarSignal::Settings));
        assert_eq!(classify(&server, &url("http://127.0.0.1:5090/bar/__ready")), BarNavigation::Signal(BarSignal::Ready));
        assert_eq!(classify(&server, &url("http://127.0.0.1:5090/bar/__drag")), BarNavigation::Signal(BarSignal::Drag));
        let sent = format!("http://127.0.0.1:5090/bar/__sent?orderId={}", ID.to_uppercase());
        assert_eq!(classify(&server, &url(&sent)), BarNavigation::Signal(BarSignal::Sent(ID.to_string())));
    }

    #[test]
    fn sent_without_valid_single_order_id_is_denied() {
        let server = default_server_url();
        for raw in [
            "http://127.0.0.1:5090/bar/__sent",
            "http://127.0.0.1:5090/bar/__sent?orderId=abc",
            "http://127.0.0.1:5090/bar/__sent?orderId=0b6e11aa-22bb-43cc-84dd-55ee66ff778z",
            "http://127.0.0.1:5090/bar/__sent?orderId=0b6e11aa-22bb-43cc-84dd-55ee66ff7788&orderId=0b6e11aa-22bb-43cc-84dd-55ee66ff7788",
        ] {
            assert_eq!(classify(&server, &url(raw)), BarNavigation::Deny, "{raw}");
        }
    }

    #[test]
    fn other_paths_and_origins_are_denied() {
        let server = default_server_url();
        for raw in [
            "http://127.0.0.1:5090/w",
            "http://127.0.0.1:5090/bar/__close/x",
            "http://127.0.0.1:5091/bar/__close",
            "http://127.0.0.1:5091/bar/__ready",
            "http://127.0.0.1:5090/bar/__toggle-answer/x",
            "http://127.0.0.1:5090/bar/__settings/x",
            "http://127.0.0.1:5091/bar/__settings",
            "https://evil.example/bar/__settings",
            "https://evil.example/bar/__close",
            "about:blank",
        ] {
            assert_eq!(classify(&server, &url(raw)), BarNavigation::Deny, "{raw}");
        }
    }
}
