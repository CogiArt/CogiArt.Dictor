// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Reserved same-origin paths through which the input bar /bar talks to the desktop shell without any Tauri IPC: the bar page
 * navigates there, the shell cancels the navigation and acts. They are mirrored in the shell
 * (`CogiArt.Dictor.Shell/src-tauri/src/bar_signal.rs`) and must stay equal. They are sent only when the bar is hosted by a shell
 * (the client shell's marker, the former Dictor marker, or the query BAR_SHELL_PARAMETER=BAR_SHELL_VALUE); in a plain browser the
 * bar keeps its page, and sign-in and settings open the real pages instead.
 * - BAR_CLOSE_URL: fold the bar, the chat panel and the text window back into the circle (the chevron).
 * - BAR_ESCAPE_URL: Escape in the bar; the shell hides the chat panel when it is visible, else folds like BAR_CLOSE_URL.
 * - BAR_SENT_URL with BAR_ORDER_PARAMETER: an order was created or continued; show the chat panel docked to the bar.
 * - BAR_LOGIN_URL: open the text window on the sign-in page.
 * - BAR_TOGGLE_ANSWER_URL: show or hide the chat panel (the speech-bubbles command).
 * - BAR_SETTINGS_URL: open the settings page in the text window above the bar (the gear command).
 * - BAR_READY_URL: the bar page has started; the shell keeps the bar hidden until then. It carries the signal contract the page
 *   speaks (BAR_CONTRACT_PARAMETER=BAR_CONTRACT_VALUE).
 * - BAR_DRAG_URL: the primary button went down on the grip; the shell moves the bar window while the button is held.
 */
export const BAR_CLOSE_URL = '/bar/__close';
export const BAR_ESCAPE_URL = '/bar/__escape';
export const BAR_SENT_URL = '/bar/__sent';
export const BAR_LOGIN_URL = '/bar/__login';
export const BAR_ORDER_PARAMETER = 'orderId';
export const BAR_TOGGLE_ANSWER_URL = '/bar/__toggle-answer';
export const BAR_SETTINGS_URL = '/bar/__settings';
export const BAR_READY_URL = '/bar/__ready';
export const BAR_CONTRACT_PARAMETER = 'contract';
export const BAR_CONTRACT_VALUE = '1';
export const BAR_DRAG_URL = '/bar/__drag';
export const BAR_SHELL_PARAMETER = 'shell';
export const BAR_SHELL_VALUE = '1';
