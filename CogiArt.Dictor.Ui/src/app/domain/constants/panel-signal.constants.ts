// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Reserved same-origin paths through which the chat panel /panel talks to the desktop shell without any Tauri IPC, like the bar
 * (bar-signal.constants.ts): the panel page navigates there, the shell cancels the navigation and acts. They are mirrored in the shell
 * (`CogiArt.Dictor.Shell/src-tauri/src/panel_signal.rs`) and must stay equal. The panel sends them only inside a shell window.
 * - PANEL_CLOSE_URL: hide the panel (× or Escape in the panel); the keyboard focus goes back to the bar.
 * - PANEL_OPEN_URL with BAR_ORDER_PARAMETER (bar-signal.constants.ts): open the order's full draft page (/orders/<id>) in the normal text
 *   window.
 * A panel page the shell creates for an order just sent starts with the query parameter ORDER_QUERY_PARAMETER (app-paths.constants.ts).
 */
export const PANEL_CLOSE_URL = '/panel/__close';
export const PANEL_OPEN_URL = '/panel/__open';
