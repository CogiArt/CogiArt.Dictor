// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Tells whether two model base URLs point to the same scheme, host and port. The API keeps a stored key only while they do, so the
 * settings page warns when the owner changes the host without entering the key again. An unreadable URL never counts as the same.
 * @param first - One base URL
 * @param second - The other base URL
 */
export function sameOrigin(first: string, second: string): boolean {
  try {
    return new URL(first).origin === new URL(second).origin;
  } catch {
    return false;
  }
}
