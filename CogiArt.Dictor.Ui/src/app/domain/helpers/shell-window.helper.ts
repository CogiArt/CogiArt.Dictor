// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Tells whether a page runs in a window of a desktop shell: the client shell announces itself with its marker (read like
 * KcShellHostService of CogiArt.Common does); SHELL_MARKER, which Dictor's former shell defines as true, stays as a provisional alias.
 * shellKeepsOnFold tells whether the client shell (contract 2) only hides a folded page and never loads it anew for that;
 * isShellFoldedMessage whether a message of the shell says that the bar is being folded.
 * @param view - The window of the page; null outside a browser
 */
import { KC_SHELL_MARKER } from '@cogiart/common/core/shell/kc-shell.constants';
import { kcShellContract } from '@cogiart/common/core/shell/kc-shell-host.helper';
import { SHELL_MARKER } from '../constants/shell-signal.constants';

export function isShellWindow(view: Window | null | undefined): boolean {
  if (view === null || view === undefined) return false;
  return kcShellContract(view) !== null || (view as unknown as Record<string, unknown>)[SHELL_MARKER] === true;
}

const HAND_OVER_CONTRACT = 2;

export function shellKeepsOnFold(view: Window): boolean {
  const contract = kcShellContract(view);
  if (contract === null || contract < HAND_OVER_CONTRACT) return false;
  const marker = (view as unknown as Record<string, { keepsOnFold?: unknown } | undefined>)[KC_SHELL_MARKER];
  return marker?.keepsOnFold === true;
}

export function isShellFoldedMessage(data: unknown): boolean {
  if (typeof data !== 'object' || data === null) return false;
  const message = data as { kc?: unknown; type?: unknown };
  return message.kc === HAND_OVER_CONTRACT && message.type === 'folded';
}
