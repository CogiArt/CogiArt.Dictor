// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The part of Tauri's injected window.__TAURI_INTERNALS__ that the circle page uses: invoke a shell command.
 */
export interface TauriInternals {
  invoke(command: string, args?: Record<string, unknown>): Promise<unknown>;
}
