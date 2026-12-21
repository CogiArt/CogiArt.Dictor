// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! Entry point of the Dictor desktop shell (GUI subsystem: no console window, also in debug builds).

#![windows_subsystem = "windows"]

fn main() {
    dictor_shell_lib::run();
}
