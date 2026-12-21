// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! How the remote chat panel page (`/panel`, no Tauri IPC) talks to the shell, the same way as the bar (`bar_signal`): it
//! navigates to a reserved same-origin path, the shell cancels that navigation in `on_navigation` and acts. The paths are
//! mirrored in the UI constants `CogiArt.Dictor.Ui/src/app/domain/constants/panel-signal.constants.ts` and must stay equal.
//! - `/panel/__close`: hide the panel (× or Escape in the panel); the keyboard focus goes back to the bar.
//! - `/panel/__open?orderId=<uuid>`: open the order's full draft page (`/orders/<id>`) in the normal text window.
//! - `/api/filings/<uuid>/download`: the download of a filed draft (a link with the download attribute) may start; the API
//!   answers it as an attachment, so the panel page stays where it is.
//! Everything else stays blocked; the panel never leaves `/panel`.

use crate::bar_signal::{is_uuid, uuid_parameter, BAR_ORDER_PARAMETER};
use crate::server_url::is_allowed_navigation;
use url::Url;

pub const PANEL_PATH: &str = "/panel";
pub const PANEL_CLOSE_PATH: &str = "/panel/__close";
pub const PANEL_OPEN_PATH: &str = "/panel/__open";
const FILING_DOWNLOAD_PREFIX: &str = "/api/filings/";
const FILING_DOWNLOAD_SUFFIX: &str = "/download";

#[derive(Debug, PartialEq, Eq)]
pub enum PanelSignal {
    Close,
    Open(String),
}

#[derive(Debug, PartialEq, Eq)]
pub enum PanelNavigation {
    /// The panel page itself, or the download of a filed draft.
    Allow,
    /// A reserved path: cancel the navigation and act.
    Signal(PanelSignal),
    /// Anything else stays blocked.
    Deny,
}

/// Decides what a navigation of the panel window means. Only targets on the server's origin count.
pub fn classify(server: &Url, target: &Url) -> PanelNavigation {
    if !is_allowed_navigation(server, target) || target.scheme() != server.scheme() {
        return PanelNavigation::Deny;
    }
    match target.path() {
        PANEL_PATH => PanelNavigation::Allow,
        PANEL_CLOSE_PATH => PanelNavigation::Signal(PanelSignal::Close),
        PANEL_OPEN_PATH => match uuid_parameter(target, BAR_ORDER_PARAMETER) {
            Some(id) => PanelNavigation::Signal(PanelSignal::Open(id)),
            None => PanelNavigation::Deny,
        },
        path if is_filing_download(path) => PanelNavigation::Allow,
        _ => PanelNavigation::Deny,
    }
}

fn is_filing_download(path: &str) -> bool {
    path.strip_prefix(FILING_DOWNLOAD_PREFIX)
        .and_then(|rest| rest.strip_suffix(FILING_DOWNLOAD_SUFFIX))
        .is_some_and(is_uuid)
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
    fn panel_page_and_filing_download_are_allowed() {
        let server = default_server_url();
        assert_eq!(classify(&server, &url("http://127.0.0.1:5090/panel")), PanelNavigation::Allow);
        assert_eq!(classify(&server, &url("http://127.0.0.1:5090/panel?order=x")), PanelNavigation::Allow);
        let download = format!("http://127.0.0.1:5090/api/filings/{ID}/download");
        assert_eq!(classify(&server, &url(&download)), PanelNavigation::Allow);
    }

    #[test]
    fn reserved_paths_become_signals() {
        let server = default_server_url();
        assert_eq!(classify(&server, &url("http://127.0.0.1:5090/panel/__close")), PanelNavigation::Signal(PanelSignal::Close));
        let open = format!("http://127.0.0.1:5090/panel/__open?orderId={}", ID.to_uppercase());
        assert_eq!(classify(&server, &url(&open)), PanelNavigation::Signal(PanelSignal::Open(ID.to_string())));
    }

    #[test]
    fn open_without_a_single_valid_order_id_is_denied() {
        let server = default_server_url();
        for raw in [
            "http://127.0.0.1:5090/panel/__open",
            "http://127.0.0.1:5090/panel/__open?orderId=abc",
            "http://127.0.0.1:5090/panel/__open?orderId=0b6e11aa-22bb-43cc-84dd-55ee66ff7788&orderId=0b6e11aa-22bb-43cc-84dd-55ee66ff7788",
        ] {
            assert_eq!(classify(&server, &url(raw)), PanelNavigation::Deny, "{raw}");
        }
    }

    #[test]
    fn other_paths_and_origins_are_denied() {
        let server = default_server_url();
        for raw in [
            "http://127.0.0.1:5090/w",
            "http://127.0.0.1:5090/bar",
            "http://127.0.0.1:5090/login",
            "http://127.0.0.1:5090/panel/__close/x",
            "http://127.0.0.1:5090/api/filings/abc/download",
            "http://127.0.0.1:5090/api/filings/0b6e11aa-22bb-43cc-84dd-55ee66ff7788",
            "http://127.0.0.1:5090/api/drafts/0b6e11aa-22bb-43cc-84dd-55ee66ff7788/download",
            "http://127.0.0.1:5091/panel/__close",
            "https://evil.example/panel/__close",
            "file:///C:/Users/owner/offerte.docx",
            "about:blank",
        ] {
            assert_eq!(classify(&server, &url(raw)), PanelNavigation::Deny, "{raw}");
        }
    }
}
