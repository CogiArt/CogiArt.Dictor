// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Pennino's microphone permission reset for Klacks.Common (KC_MIC_PERMISSION_RESET), given only inside a shell window: it navigates
 * to the reserved path SHELL_MIC_RESET_URL; the shell cancels the navigation, makes WebView2 forget the microphone decision of the
 * server origin and reloads the window (so the microphone test starts afresh after the reload). In a plain browser there is no reset
 * (undefined), because a page cannot reset its own permission and the navigation would leave the page.
 * @param view - The window of the page
 */
import { SHELL_MIC_RESET_URL } from '../../domain/constants/shell-signal.constants';
import { isShellWindow } from '../../domain/helpers/shell-window.helper';

export function shellMicPermissionReset(view: Window | null | undefined): (() => Promise<void>) | undefined {
  if (!isShellWindow(view)) return undefined;
  return () => {
    view?.location.assign(SHELL_MIC_RESET_URL);
    return Promise.resolve();
  };
}
