// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

export interface BarOrderState {
  readonly modelConfigured: boolean;
  readonly revising: boolean;
  readonly revisingVerbatim: boolean;
  /** The owner switched "take the text exactly as written" on (only the bar in the bar dock offers the switch). */
  readonly verbatimChosen?: boolean;
  /** The format the owner chose for a text taken as written; without it the first one that allows it. */
  readonly templateKey?: string;
}
