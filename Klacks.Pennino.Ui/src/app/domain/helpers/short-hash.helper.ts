// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The first characters of a SHA-256 in hex, as the draft card and the filed list show it to the owner.
 * @param sha256 - The full hash (64 hex characters)
 */
import { SHORT_HASH_LENGTH } from '../constants/order-limits.constants';

export function shortHash(sha256: string): string {
  return sha256.slice(0, SHORT_HASH_LENGTH).toLowerCase();
}
