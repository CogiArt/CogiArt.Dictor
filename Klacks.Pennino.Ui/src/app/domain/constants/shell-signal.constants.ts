// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Reserved same-origin paths through which a page in a desktop shell window (the bar /bar or the answer window, which also shows the
 * settings) asks the shell for something the page cannot do itself, without any Tauri IPC. They are mirrored in the shell
 * (`Klacks.Pennino.Shell/src-tauri/src/shell_signal.rs`) and must stay equal; both shell windows cancel the navigation and act.
 * - SHELL_MIC_RESET_URL: forget the microphone decision WebView2 stored for the server origin, then reload the window, so the next
 *   recording asks again (the shell grants the microphone).
 * - SHELL_MIC_PRIVACY_URL: open the Windows privacy settings of the microphone (ms-settings:privacy-microphone), when Windows itself
 *   blocks desktop apps from the microphone.
 * - SHELL_MARKER: the global the shell defines in its windows before any page script runs (an initialization script); a page sends the
 *   two signals only when it is set, because in a plain browser the navigation would really happen.
 */
export const SHELL_MIC_RESET_URL = '/__shell/mic-reset';
export const SHELL_MIC_PRIVACY_URL = '/__shell/mic-privacy';
export const SHELL_MARKER = '__PENNINO_SHELL__';
