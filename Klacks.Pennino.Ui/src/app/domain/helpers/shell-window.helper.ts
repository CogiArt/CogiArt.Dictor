// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Tells whether a page runs in a window of Pennino's desktop shell: the shell defines SHELL_MARKER as true before any page script.
 * @param view - The window of the page; null outside a browser
 */
import { SHELL_MARKER } from '../constants/shell-signal.constants';

export function isShellWindow(view: Window | null | undefined): boolean {
  return view !== null && view !== undefined && (view as unknown as Record<string, unknown>)[SHELL_MARKER] === true;
}
