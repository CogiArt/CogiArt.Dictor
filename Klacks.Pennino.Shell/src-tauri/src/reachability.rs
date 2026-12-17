// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! A quick check whether the Pennino server accepts connections at all (a TCP connect to its host and port with a short
//! timeout), done before the shell shows a window that loads a server page. It blocks, so callers run it off the main
//! thread. It proves only that the port answers, not that the page loads; the bar's ready signal covers the rest.

use std::net::TcpStream;
use std::time::Duration;
use url::Url;

pub const PROBE_TIMEOUT: Duration = Duration::from_millis(1500);

/// True when a TCP connection to the server's host and port succeeds within the timeout.
pub fn server_reachable(server: &Url, timeout: Duration) -> bool {
    let Ok(addresses) = server.socket_addrs(|| None) else { return false };
    addresses.iter().any(|address| TcpStream::connect_timeout(address, timeout).is_ok())
}

#[cfg(test)]
mod tests {
    use super::*;
    use std::net::TcpListener;

    const SHORT: Duration = Duration::from_millis(500);

    #[test]
    fn listening_port_is_reachable() {
        let listener = TcpListener::bind("127.0.0.1:0").unwrap();
        let port = listener.local_addr().unwrap().port();
        let server = Url::parse(&format!("http://127.0.0.1:{port}/")).unwrap();
        assert!(server_reachable(&server, SHORT));
    }

    #[test]
    fn closed_port_is_not_reachable() {
        let port = {
            let listener = TcpListener::bind("127.0.0.1:0").unwrap();
            listener.local_addr().unwrap().port()
        };
        let server = Url::parse(&format!("http://127.0.0.1:{port}/")).unwrap();
        assert!(!server_reachable(&server, SHORT));
    }
}
