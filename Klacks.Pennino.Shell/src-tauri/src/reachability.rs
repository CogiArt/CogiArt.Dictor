// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! A quick check whether the Pennino server answers, done before the shell shows a window that loads a server page. It blocks,
//! so callers run it off the main thread. For a loopback http server the check also proves that the program on the port is
//! this computer's Pennino and not another program that took the port first: the API writes a random secret at every start
//! into a file only the current user can read, and the shell asks `GET api/instance/ping?nonce=` with a fresh random nonce and
//! accepts only the HMAC-SHA256 of the nonce under that secret (compared in constant time). The file is read again for every
//! check, because the secret changes with every API start. A wrong, missing or late answer counts as unreachable. An installed
//! Pennino (Windows service `KlacksPennino`) has no secret file in the user's profile; there the port owner proves the server
//! (`service_identity`), and the secret file is not consulted. For a remote
//! https server only a TCP connect is checked; TLS proves the server there. The bar's ready signal covers the page load itself.

use sha2::{Digest, Sha256};
use std::io::{Read, Write};
use std::net::{SocketAddr, TcpStream};
use std::path::{Path, PathBuf};
use std::time::Duration;
use url::Url;

use crate::server_url::is_loopback_host;
use crate::service_identity::{installed_service, service_owns_port, ServiceState};

pub const PROBE_TIMEOUT: Duration = Duration::from_millis(1500);

const SECRET_FOLDER: &str = "Klacks.Pennino";
const SECRET_FILE: &str = "instance-secret";
const LOCAL_APP_DATA: &str = "LOCALAPPDATA";
const PING_PATH: &str = "/api/instance/ping?nonce=";
const PROOF_FIELD: &str = "\"proof\":\"";
const STATUS_OK: &str = " 200 ";
const HEADER_END: &str = "\r\n\r\n";
const NONCE_BYTES: usize = 32;
const PROOF_HEX_LENGTH: usize = 64;
const MAX_ANSWER_BYTES: u64 = 8192;
const HMAC_BLOCK: usize = 64;
const INNER_PAD: u8 = 0x36;
const OUTER_PAD: u8 = 0x5c;
const SCHEME_HTTP: &str = "http";

/// True when the server answers within the timeout; for a loopback http server only when it is also this computer's Pennino: with
/// the installed service `KlacksPennino` when the service owns every listener on the port, otherwise (development) when the server
/// proves the instance secret.
pub fn server_reachable(server: &Url, timeout: Duration) -> bool {
    if !needs_identity(server) {
        return tcp_connects(server, timeout);
    }
    match installed_service() {
        ServiceState::Absent => secret_file().is_some_and(|file| instance_answers(server, timeout, &file)),
        ServiceState::NotRunning => false,
        ServiceState::Running(pid) => installed_instance_answers(server, timeout, pid),
    }
}

/// True when the service process owns every listener on the server's port and the server accepts a connection.
fn installed_instance_answers(server: &Url, timeout: Duration, service_pid: u32) -> bool {
    server.port_or_known_default().is_some_and(|port| service_owns_port(service_pid, port)) && tcp_connects(server, timeout)
}

/// True for plain http to a loopback host: there a foreign program could hold the port.
pub fn needs_identity(server: &Url) -> bool {
    server.scheme() == SCHEME_HTTP && is_loopback_host(server)
}

fn secret_file() -> Option<PathBuf> {
    std::env::var_os(LOCAL_APP_DATA).map(|folder| PathBuf::from(folder).join(SECRET_FOLDER).join(SECRET_FILE))
}

fn tcp_connects(server: &Url, timeout: Duration) -> bool {
    let Ok(addresses) = server.socket_addrs(|| None) else { return false };
    addresses.iter().any(|address| TcpStream::connect_timeout(address, timeout).is_ok())
}

/// True when the server at the URL proves the secret stored in the file.
pub fn instance_answers(server: &Url, timeout: Duration, secret_file: &Path) -> bool {
    let Some(secret) = std::fs::read_to_string(secret_file).ok().and_then(|text| decode_hex(text.trim())) else { return false };
    let mut nonce = [0u8; NONCE_BYTES];
    if getrandom::fill(&mut nonce).is_err() {
        return false;
    }
    let expected = encode_hex(&hmac_sha256(&secret, &nonce));
    let Ok(addresses) = server.socket_addrs(|| None) else { return false };
    addresses.iter().any(|address| {
        ask_proof(address, &encode_hex(&nonce), timeout).is_some_and(|proof| constant_time_equal(proof.as_bytes(), expected.as_bytes()))
    })
}

fn ask_proof(address: &SocketAddr, nonce_hex: &str, timeout: Duration) -> Option<String> {
    let mut stream = TcpStream::connect_timeout(address, timeout).ok()?;
    stream.set_read_timeout(Some(timeout)).ok()?;
    stream.set_write_timeout(Some(timeout)).ok()?;
    let request = format!("GET {PING_PATH}{nonce_hex} HTTP/1.0\r\nHost: {address}\r\nAccept: application/json\r\n\r\n");
    stream.write_all(request.as_bytes()).ok()?;
    let mut answer = Vec::new();
    stream.take(MAX_ANSWER_BYTES).read_to_end(&mut answer).ok()?;
    parse_proof(&String::from_utf8_lossy(&answer))
}

fn parse_proof(answer: &str) -> Option<String> {
    let (head, body) = answer.split_once(HEADER_END)?;
    let status_line = head.lines().next()?;
    if !status_line.contains(STATUS_OK) {
        return None;
    }
    let start = body.find(PROOF_FIELD)? + PROOF_FIELD.len();
    let proof = body.get(start..start + PROOF_HEX_LENGTH)?;
    proof.bytes().all(|byte| byte.is_ascii_hexdigit()).then(|| proof.to_ascii_lowercase())
}

fn hmac_sha256(key: &[u8], message: &[u8]) -> Vec<u8> {
    let mut block = [0u8; HMAC_BLOCK];
    if key.len() > HMAC_BLOCK {
        let hashed = Sha256::digest(key);
        block[..hashed.len()].copy_from_slice(&hashed);
    } else {
        block[..key.len()].copy_from_slice(key);
    }
    let mut inner = Sha256::new();
    inner.update(block.map(|byte| byte ^ INNER_PAD));
    inner.update(message);
    let inner_hash = inner.finalize();
    let mut outer = Sha256::new();
    outer.update(block.map(|byte| byte ^ OUTER_PAD));
    outer.update(inner_hash);
    outer.finalize().to_vec()
}

fn constant_time_equal(left: &[u8], right: &[u8]) -> bool {
    left.len() == right.len() && left.iter().zip(right).fold(0u8, |difference, (a, b)| difference | (a ^ b)) == 0
}

fn encode_hex(bytes: &[u8]) -> String {
    bytes.iter().map(|byte| format!("{byte:02x}")).collect()
}

fn decode_hex(text: &str) -> Option<Vec<u8>> {
    if text.is_empty() || text.len() % 2 != 0 {
        return None;
    }
    (0..text.len()).step_by(2).map(|index| u8::from_str_radix(text.get(index..index + 2)?, 16).ok()).collect()
}

#[cfg(test)]
mod tests {
    use super::*;
    use std::net::TcpListener;
    use std::thread;

    const SHORT: Duration = Duration::from_millis(500);
    const SECRET_HEX: &str = "00112233445566778899aabbccddeeff00112233445566778899aabbccddeeff";

    fn secret_in_temp(name: &str, content: &str) -> PathBuf {
        let path = std::env::temp_dir().join(format!("pennino-shell-test-{name}-{}", std::process::id()));
        std::fs::write(&path, content).unwrap();
        path
    }

    /// A one-shot server on a free loopback port that answers the ping with the proof under the given secret.
    fn fake_server(secret_hex: &'static str) -> Url {
        let listener = TcpListener::bind("127.0.0.1:0").unwrap();
        let port = listener.local_addr().unwrap().port();
        thread::spawn(move || {
            let (mut stream, _) = listener.accept().unwrap();
            let mut request = [0u8; 1024];
            let read = stream.read(&mut request).unwrap();
            let text = String::from_utf8_lossy(&request[..read]).to_string();
            let nonce = text.split("nonce=").nth(1).unwrap().split(' ').next().unwrap().to_string();
            let proof = encode_hex(&hmac_sha256(&decode_hex(secret_hex).unwrap(), &decode_hex(&nonce).unwrap()));
            let body = format!("{{\"proof\":\"{proof}\"}}");
            let answer = format!("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\n\r\n{body}");
            stream.write_all(answer.as_bytes()).unwrap();
        });
        Url::parse(&format!("http://127.0.0.1:{port}/")).unwrap()
    }

    #[test]
    fn hmac_matches_rfc_4231_case_2() {
        let mac = hmac_sha256(b"Jefe", b"what do ya want for nothing?");
        assert_eq!(encode_hex(&mac), "5bdcc146bf60754e6a042426089575c75a003f089d2739839dec58b964ec3843");
    }

    #[test]
    fn the_instance_that_knows_the_secret_is_reachable() {
        let file = secret_in_temp("right", SECRET_HEX);
        assert!(instance_answers(&fake_server(SECRET_HEX), SHORT, &file));
    }

    #[test]
    fn a_program_without_the_secret_on_the_port_is_unreachable() {
        let file = secret_in_temp("wrong", SECRET_HEX);
        let other = "ffeeddccbbaa99887766554433221100ffeeddccbbaa99887766554433221100";
        assert!(!instance_answers(&fake_server(other), SHORT, &file));
    }

    #[test]
    fn a_listener_that_never_answers_is_unreachable() {
        let listener = TcpListener::bind("127.0.0.1:0").unwrap();
        let port = listener.local_addr().unwrap().port();
        let server = Url::parse(&format!("http://127.0.0.1:{port}/")).unwrap();
        let file = secret_in_temp("silent", SECRET_HEX);
        assert!(!instance_answers(&server, SHORT, &file));
        drop(listener);
    }

    #[test]
    fn a_missing_or_broken_secret_file_is_unreachable() {
        let missing = std::env::temp_dir().join("pennino-shell-test-no-such-file");
        assert!(!instance_answers(&fake_server(SECRET_HEX), SHORT, &missing));
        let broken = secret_in_temp("broken", "not hex");
        assert!(!instance_answers(&fake_server(SECRET_HEX), SHORT, &broken));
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

    #[test]
    fn only_plain_http_to_loopback_needs_the_identity_proof() {
        assert!(needs_identity(&Url::parse("http://127.0.0.1:5090/").unwrap()));
        assert!(needs_identity(&Url::parse("http://localhost:5090/").unwrap()));
        assert!(!needs_identity(&Url::parse("https://pennino.example.ch/").unwrap()));
    }

    #[test]
    fn a_remote_https_server_is_checked_by_tcp_only() {
        let listener = TcpListener::bind("127.0.0.1:0").unwrap();
        let port = listener.local_addr().unwrap().port();
        let server = Url::parse(&format!("https://127.0.0.1:{port}/")).unwrap();
        assert!(server_reachable(&server, SHORT));
    }

    #[test]
    fn a_proof_needs_status_200_and_64_hex_digits() {
        let proof = "a".repeat(PROOF_HEX_LENGTH);
        assert_eq!(parse_proof(&format!("HTTP/1.1 200 OK\r\n\r\n{{\"proof\":\"{proof}\"}}")), Some(proof.clone()));
        assert_eq!(parse_proof(&format!("HTTP/1.1 404 Not Found\r\n\r\n{{\"proof\":\"{proof}\"}}")), None);
        assert_eq!(parse_proof("HTTP/1.1 200 OK\r\n\r\n{\"proof\":\"abc\"}"), None);
    }
}
