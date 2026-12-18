// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! Identity of an installed Pennino. The installer runs the API as the Windows service `KlacksPennino` under its own account, so the
//! instance secret of the development layout (a file in the signed-in user's profile) does not exist for the shell. Instead the shell
//! asks Windows who owns the port: the server counts as this computer's Pennino only when the service runs and every TCP listener on
//! the server's port belongs to the service's process. Only an administrator can create or change a service, so a program of the
//! user that took the port first cannot pass (the same rule as Distill's `Open-Distill.ps1`). The decision which check applies
//! depends only on whether the service exists, never on a setting a user process could change; a service that exists but does not
//! run, or that cannot be asked, counts as unreachable, and the secret file is then never consulted.

/// The Windows service name of an installed Pennino API.
pub const SERVICE_NAME: &str = "KlacksPennino";

/// What Windows says about a service.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum ServiceState {
    /// No such service: the development layout, checked by the instance secret.
    Absent,
    /// The service exists but does not run, or its state cannot be read.
    NotRunning,
    /// The service runs in the process with this id.
    Running(u32),
}

/// True when there is at least one listener and every listener belongs to the service's process (never process id 0).
pub fn listeners_belong_to(service_pid: u32, listener_pids: &[u32]) -> bool {
    service_pid != 0 && !listener_pids.is_empty() && listener_pids.iter().all(|pid| *pid == service_pid)
}

/// The state of the installed Pennino service.
pub fn installed_service() -> ServiceState {
    service_state(SERVICE_NAME)
}

/// True when the installed service runs and owns every listener on the port.
pub fn service_owns_port(service_pid: u32, port: u16) -> bool {
    listener_pids(port).is_some_and(|pids| listeners_belong_to(service_pid, &pids))
}

#[cfg(windows)]
pub fn service_state(name: &str) -> ServiceState {
    use windows_sys::Win32::Foundation::{GetLastError, ERROR_SERVICE_DOES_NOT_EXIST};
    use windows_sys::Win32::System::Services::{
        CloseServiceHandle, OpenSCManagerW, OpenServiceW, QueryServiceStatusEx, SC_MANAGER_CONNECT, SC_STATUS_PROCESS_INFO,
        SERVICE_QUERY_STATUS, SERVICE_RUNNING, SERVICE_STATUS_PROCESS,
    };

    let wide: Vec<u16> = name.encode_utf16().chain(std::iter::once(0)).collect();
    // SAFETY: every handle is checked before use and closed once; the buffer is a properly sized SERVICE_STATUS_PROCESS.
    unsafe {
        let manager = OpenSCManagerW(std::ptr::null(), std::ptr::null(), SC_MANAGER_CONNECT);
        if manager.is_null() {
            return ServiceState::NotRunning;
        }
        let service = OpenServiceW(manager, wide.as_ptr(), SERVICE_QUERY_STATUS);
        if service.is_null() {
            let error = GetLastError();
            CloseServiceHandle(manager);
            return if error == ERROR_SERVICE_DOES_NOT_EXIST { ServiceState::Absent } else { ServiceState::NotRunning };
        }
        let mut status: SERVICE_STATUS_PROCESS = std::mem::zeroed();
        let mut needed = 0u32;
        let ok = QueryServiceStatusEx(
            service,
            SC_STATUS_PROCESS_INFO,
            (&mut status as *mut SERVICE_STATUS_PROCESS).cast(),
            std::mem::size_of::<SERVICE_STATUS_PROCESS>() as u32,
            &mut needed,
        );
        CloseServiceHandle(service);
        CloseServiceHandle(manager);
        if ok != 0 && status.dwCurrentState == SERVICE_RUNNING && status.dwProcessId != 0 {
            ServiceState::Running(status.dwProcessId)
        } else {
            ServiceState::NotRunning
        }
    }
}

#[cfg(not(windows))]
pub fn service_state(_name: &str) -> ServiceState {
    ServiceState::Absent
}

/// The owning process ids of every TCP listener (IPv4 and IPv6) on the port; None when Windows cannot list them. A system without
/// an IPv6 stack (the IPv6 table answers "not supported") has no IPv6 listeners; any other failure gives None (fail closed).
#[cfg(windows)]
pub fn listener_pids(port: u16) -> Option<Vec<u32>> {
    use windows_sys::Win32::NetworkManagement::IpHelper::{
        MIB_TCP6ROW_OWNER_PID, MIB_TCPROW_OWNER_PID, TCP_TABLE_OWNER_PID_LISTENER,
    };
    use windows_sys::Win32::Foundation::ERROR_NOT_SUPPORTED;
    use windows_sys::Win32::Networking::WinSock::{AF_INET, AF_INET6};

    let mut pids = Vec::new();
    let v4 = tcp_table(AF_INET as u32, TCP_TABLE_OWNER_PID_LISTENER).ok()?;
    pids.extend(rows::<MIB_TCPROW_OWNER_PID>(&v4).filter(|row| local_port(row.dwLocalPort) == port).map(|row| row.dwOwningPid));
    let v6 = match tcp_table(AF_INET6 as u32, TCP_TABLE_OWNER_PID_LISTENER) {
        Ok(table) => table,
        Err(ERROR_NOT_SUPPORTED) => vec![0],
        Err(_) => return None,
    };
    pids.extend(rows::<MIB_TCP6ROW_OWNER_PID>(&v6).filter(|row| local_port(row.dwLocalPort) == port).map(|row| row.dwOwningPid));
    Some(pids)
}

#[cfg(not(windows))]
pub fn listener_pids(_port: u16) -> Option<Vec<u32>> {
    None
}

/// The port of a table row: the low 16 bits of the field, in network byte order.
fn local_port(field: u32) -> u16 {
    u16::from_be((field & 0xFFFF) as u16)
}

#[cfg(windows)]
const TABLE_ATTEMPTS: usize = 4;
#[cfg(windows)]
const TABLE_HEADER_BYTES: usize = std::mem::size_of::<u32>();

/// The raw table of one address family, as 4-byte aligned words (the row structs hold only `u32` and byte arrays); the error code of
/// Windows when it cannot be read.
#[cfg(windows)]
fn tcp_table(family: u32, class: windows_sys::Win32::NetworkManagement::IpHelper::TCP_TABLE_CLASS) -> Result<Vec<u32>, u32> {
    use windows_sys::Win32::Foundation::{ERROR_INSUFFICIENT_BUFFER, NO_ERROR};
    use windows_sys::Win32::NetworkManagement::IpHelper::GetExtendedTcpTable;

    let mut size = 0u32;
    for _ in 0..TABLE_ATTEMPTS {
        let mut buffer = vec![0u32; (size as usize).div_ceil(TABLE_HEADER_BYTES).max(1)];
        let mut capacity = (buffer.len() * TABLE_HEADER_BYTES) as u32;
        // SAFETY: the buffer is writable for `capacity` bytes; Windows writes at most that many and reports the size it needs.
        let result = unsafe { GetExtendedTcpTable(buffer.as_mut_ptr().cast(), &mut capacity, 0, family, class, 0) };
        match result {
            NO_ERROR => return Ok(buffer),
            ERROR_INSUFFICIENT_BUFFER => size = capacity,
            error => return Err(error),
        }
    }
    Err(ERROR_INSUFFICIENT_BUFFER)
}

/// The rows of a table: a `u32` count followed by that many rows, each checked to lie inside the buffer.
#[cfg(windows)]
fn rows<Row: Copy>(table: &[u32]) -> impl Iterator<Item = Row> + '_ {
    let bytes = std::mem::size_of_val(table);
    let row_bytes = std::mem::size_of::<Row>();
    let available = bytes.saturating_sub(TABLE_HEADER_BYTES) / row_bytes;
    let count = (table[0] as usize).min(available);
    let base = table.as_ptr().cast::<u8>();
    // SAFETY: every row index is below `available`, so each read lies inside the buffer; the buffer is u32-aligned and the rows
    // hold only u32 and byte-array fields; read_unaligned does not depend on the alignment anyway.
    (0..count).map(move |index| unsafe { base.add(TABLE_HEADER_BYTES + index * row_bytes).cast::<Row>().read_unaligned() })
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn every_listener_must_belong_to_the_service() {
        assert!(listeners_belong_to(42, &[42]));
        assert!(listeners_belong_to(42, &[42, 42]));
        assert!(!listeners_belong_to(42, &[42, 7]));
        assert!(!listeners_belong_to(42, &[7]));
    }

    #[test]
    fn no_listener_or_no_process_is_never_the_service() {
        assert!(!listeners_belong_to(42, &[]));
        assert!(!listeners_belong_to(0, &[0]));
    }

    #[test]
    fn the_port_field_is_read_in_network_byte_order() {
        let field = u32::from(5090u16.to_be());
        assert_eq!(local_port(field), 5090);
        assert_eq!(local_port(field | 0xABCD_0000), 5090);
    }

    #[cfg(windows)]
    #[test]
    fn a_listener_of_this_test_is_reported_with_this_process_as_owner() {
        let v4 = std::net::TcpListener::bind("127.0.0.1:0").unwrap();
        let port = v4.local_addr().unwrap().port();
        let pids = listener_pids(port).expect("Windows lists the listeners");
        assert!(listeners_belong_to(std::process::id(), &pids), "{pids:?}");
        assert!(!service_owns_port(std::process::id() + 1, port));
    }

    #[cfg(windows)]
    #[test]
    fn a_foreign_listener_on_another_address_of_the_same_port_is_seen() {
        let v4 = std::net::TcpListener::bind("127.0.0.1:0").unwrap();
        let port = v4.local_addr().unwrap().port();
        let Ok(_v6) = std::net::TcpListener::bind(("::1", port)) else { return };
        let pids = listener_pids(port).expect("Windows lists the listeners");
        assert_eq!(pids.len(), 2, "{pids:?}");
    }

    #[cfg(windows)]
    #[test]
    fn an_unknown_service_is_absent_and_a_system_service_runs() {
        assert_eq!(service_state("PenninoNoSuchService7f3a"), ServiceState::Absent);
        assert!(matches!(service_state("RpcSs"), ServiceState::Running(pid) if pid != 0));
    }
}
