// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Reserved same-origin paths through which the input bar /bar talks to the desktop shell without any Tauri IPC: the bar page
 * navigates there, the shell cancels the navigation and acts. They are mirrored in the shell
 * (`Klacks.Pennino.Shell/src-tauri/src/bar_signal.rs`) and must stay equal. In a plain browser the navigation really happens and
 * ends on the start page.
 * - BAR_CLOSE_URL: fold the bar and the answer window back into the circle.
 * - BAR_SENT_URL with BAR_ORDER_PARAMETER: an order was created or continued; show the answer window on it.
 * - BAR_LOGIN_URL: open the answer window on the sign-in page.
 */
export const BAR_CLOSE_URL = '/bar/__close';
export const BAR_SENT_URL = '/bar/__sent';
export const BAR_LOGIN_URL = '/bar/__login';
export const BAR_ORDER_PARAMETER = 'orderId';
