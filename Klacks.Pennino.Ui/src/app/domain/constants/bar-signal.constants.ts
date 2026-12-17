// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Reserved same-origin paths through which the input bar /bar talks to the desktop shell without any Tauri IPC: the bar page
 * navigates there, the shell cancels the navigation and acts. They are mirrored in the shell
 * (`Klacks.Pennino.Shell/src-tauri/src/bar_signal.rs`) and must stay equal. In a plain browser the navigation really happens and
 * ends on the start page.
 * - BAR_CLOSE_URL: fold the bar and the answer window back into the circle.
 * - BAR_SENT_URL with BAR_ORDER_PARAMETER: an order was created or continued; show the answer window on it.
 * - BAR_LOGIN_URL: open the answer window on the sign-in page.
 * - BAR_TOGGLE_ANSWER_URL: show or hide the answer window (the speech-bubbles command).
 * - BAR_SETTINGS_URL: open the settings page in the answer window above the bar (the gear command).
 * - BAR_READY_URL: the bar page has started; sent only when the shell loaded it (query BAR_SHELL_PARAMETER=BAR_SHELL_VALUE), because
 *   in a plain browser the navigation would leave the page. The shell keeps the bar hidden until then.
 * - BAR_DRAG_URL: the primary button went down on the grip; the shell moves the bar window while the button is held (also only
 *   in the shell).
 */
export const BAR_CLOSE_URL = '/bar/__close';
export const BAR_SENT_URL = '/bar/__sent';
export const BAR_LOGIN_URL = '/bar/__login';
export const BAR_ORDER_PARAMETER = 'orderId';
export const BAR_TOGGLE_ANSWER_URL = '/bar/__toggle-answer';
export const BAR_SETTINGS_URL = '/bar/__settings';
export const BAR_READY_URL = '/bar/__ready';
export const BAR_DRAG_URL = '/bar/__drag';
export const BAR_SHELL_PARAMETER = 'shell';
export const BAR_SHELL_VALUE = '1';
