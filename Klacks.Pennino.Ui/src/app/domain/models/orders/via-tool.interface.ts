// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The origin marker of a message an external AI tool wrote: the label of its key and the last four characters of the key.
 */
export interface ViaTool {
  readonly label: string;
  readonly displaySuffix: string;
}
