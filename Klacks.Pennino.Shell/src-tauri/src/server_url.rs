// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! The one place that decides which server URL the shell may load and where the text window may navigate.
//! Rule (Z16): https to any host, plain http only to a loopback host (127.0.0.0/8, ::1, localhost) for development.

use std::fmt;
use url::{Host, Url};

pub const DEFAULT_SERVER_URL: &str = "http://127.0.0.1:5090/";
const SETTINGS_PATH: &str = "settings";
const SCHEME_HTTPS: &str = "https";
const SCHEME_HTTP: &str = "http";
const SCHEME_BLOB: &str = "blob";
const LOCALHOST: &str = "localhost";

#[derive(Debug, PartialEq, Eq)]
pub enum ServerUrlError {
    Unparsable,
    SchemeNotAllowed,
    PlainHttpNotLoopback,
    MissingHost,
    CredentialsInUrl,
}

impl fmt::Display for ServerUrlError {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        let text = match self {
            Self::Unparsable => "the server URL cannot be parsed",
            Self::SchemeNotAllowed => "only https (or http to a loopback host) is allowed",
            Self::PlainHttpNotLoopback => "plain http is only allowed to 127.0.0.1, ::1 or localhost",
            Self::MissingHost => "the server URL has no host",
            Self::CredentialsInUrl => "the server URL must not contain a user name or password",
        };
        f.write_str(text)
    }
}

/// Parses and validates a server URL and reduces it to its origin (scheme, host, port) with a trailing slash.
pub fn parse_server_url(raw: &str) -> Result<Url, ServerUrlError> {
    let url = Url::parse(raw.trim()).map_err(|_| ServerUrlError::Unparsable)?;
    if !url.username().is_empty() || url.password().is_some() {
        return Err(ServerUrlError::CredentialsInUrl);
    }
    if url.host().is_none() {
        return Err(ServerUrlError::MissingHost);
    }
    match url.scheme() {
        SCHEME_HTTPS => {}
        SCHEME_HTTP if is_loopback_host(&url) => {}
        SCHEME_HTTP => return Err(ServerUrlError::PlainHttpNotLoopback),
        _ => return Err(ServerUrlError::SchemeNotAllowed),
    }
    Url::parse(&url.origin().ascii_serialization()).map_err(|_| ServerUrlError::Unparsable)
}

/// The default server URL (local development server).
pub fn default_server_url() -> Url {
    Url::parse(DEFAULT_SERVER_URL).expect("the default server URL is valid")
}

/// The settings page of the server UI.
pub fn settings_url(server: &Url) -> Url {
    server.join(SETTINGS_PATH).unwrap_or_else(|_| server.clone())
}

/// True when the text window may show the target: same origin as the server, a blob URL of that origin, or, for a
/// loopback http server, another loopback host on the same port (the server redirects localhost to 127.0.0.1).
pub fn is_allowed_navigation(server: &Url, target: &Url) -> bool {
    let effective = if target.scheme() == SCHEME_BLOB {
        match Url::parse(target.path()) {
            Ok(inner) => inner,
            Err(_) => return false,
        }
    } else {
        target.clone()
    };
    if effective.origin() == server.origin() {
        return true;
    }
    server.scheme() == SCHEME_HTTP
        && effective.scheme() == SCHEME_HTTP
        && is_loopback_host(server)
        && is_loopback_host(&effective)
        && effective.port_or_known_default() == server.port_or_known_default()
}

/// True when a link may be handed to the default browser (only web links, never file:, javascript: or custom schemes).
pub fn is_external_web_link(target: &Url) -> bool {
    matches!(target.scheme(), SCHEME_HTTPS | SCHEME_HTTP) && target.host().is_some()
}

pub(crate) fn is_loopback_host(url: &Url) -> bool {
    match url.host() {
        Some(Host::Ipv4(address)) => address.is_loopback(),
        Some(Host::Ipv6(address)) => address.is_loopback(),
        Some(Host::Domain(domain)) => domain.eq_ignore_ascii_case(LOCALHOST),
        None => false,
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn url(raw: &str) -> Url {
        Url::parse(raw).unwrap()
    }

    #[test]
    fn accepts_https_any_host_and_reduces_to_origin() {
        let parsed = parse_server_url("https://pennino.example.ch/some/path?x=1").unwrap();
        assert_eq!(parsed.as_str(), "https://pennino.example.ch/");
    }

    #[test]
    fn accepts_http_loopback_hosts() {
        for raw in ["http://127.0.0.1:5090", "http://localhost:5090/", "http://[::1]:5090", "http://LOCALHOST:5090"] {
            assert!(parse_server_url(raw).is_ok(), "{raw}");
        }
    }

    #[test]
    fn rejects_http_to_other_hosts() {
        for raw in ["http://192.168.1.10:5090", "http://pennino.example.ch", "http://127.0.0.1.evil.com", "http://0.0.0.0:5090"] {
            assert_eq!(parse_server_url(raw), Err(ServerUrlError::PlainHttpNotLoopback), "{raw}");
        }
    }

    #[test]
    fn rejects_other_schemes_credentials_and_garbage() {
        assert_eq!(parse_server_url("file:///C:/x"), Err(ServerUrlError::MissingHost));
        assert_eq!(parse_server_url("ftp://example.ch"), Err(ServerUrlError::SchemeNotAllowed));
        assert_eq!(parse_server_url("https://user:pw@example.ch"), Err(ServerUrlError::CredentialsInUrl));
        assert_eq!(parse_server_url("not a url"), Err(ServerUrlError::Unparsable));
    }

    #[test]
    fn settings_url_appends_path() {
        assert_eq!(settings_url(&default_server_url()).as_str(), "http://127.0.0.1:5090/settings");
    }

    #[test]
    fn navigation_same_origin_only() {
        let server = url("https://pennino.example.ch/");
        assert!(is_allowed_navigation(&server, &url("https://pennino.example.ch/orders/1")));
        assert!(!is_allowed_navigation(&server, &url("https://pennino.example.ch.evil.com/")));
        assert!(!is_allowed_navigation(&server, &url("http://pennino.example.ch/")));
        assert!(!is_allowed_navigation(&server, &url("https://pennino.example.ch:8443/")));
        assert!(!is_allowed_navigation(&server, &url("https://other.example.ch/")));
    }

    #[test]
    fn navigation_blob_of_server_origin_only() {
        let server = default_server_url();
        assert!(is_allowed_navigation(&server, &url("blob:http://127.0.0.1:5090/0b6e-11")));
        assert!(!is_allowed_navigation(&server, &url("blob:https://evil.com/0b6e-11")));
        assert!(!is_allowed_navigation(&server, &url("data:text/html,hi")));
    }

    #[test]
    fn a_dropped_file_is_neither_a_navigation_nor_a_browser_link() {
        let file = url("file:///C:/Users/owner/offerte.docx");
        assert!(!is_allowed_navigation(&default_server_url(), &file));
        assert!(!is_external_web_link(&file));
    }

    #[test]
    fn navigation_loopback_aliases_on_same_port() {
        let server = url("http://localhost:5090/");
        assert!(is_allowed_navigation(&server, &url("http://127.0.0.1:5090/login")));
        assert!(!is_allowed_navigation(&server, &url("http://127.0.0.1:5091/")));
    }

    #[test]
    fn external_links_only_web() {
        assert!(is_external_web_link(&url("https://example.ch/")));
        assert!(!is_external_web_link(&url("file:///C:/Windows")));
        assert!(!is_external_web_link(&url("javascript:alert(1)")));
        assert!(!is_external_web_link(&url("ms-settings:privacy")));
    }
}
