// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Tells whether a page runs in a window of a desktop shell: the client shell announces itself with its marker (read like
 * KcShellHostService of CogiArt.Common does); SHELL_MARKER, which Dictor's former shell defines as true, stays as a provisional alias.
 * @param view - The window of the page; null outside a browser
 */
import { kcShellContract } from '@cogiart/common/core/shell/kc-shell-host.helper';
import { SHELL_MARKER } from '../constants/shell-signal.constants';

export function isShellWindow(view: Window | null | undefined): boolean {
  if (view === null || view === undefined) return false;
  return kcShellContract(view) !== null || (view as unknown as Record<string, unknown>)[SHELL_MARKER] === true;
}
