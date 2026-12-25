// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Finds the start of a Markdown link or image address, `](` followed by the address.
 */
export const LINK_ADDRESS = /\]\([^\s)]/;
