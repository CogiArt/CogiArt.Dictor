// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * How the order input is laid out: "full" in the answer window (text area, switch, format), "bar" in the input bar (one line,
 * Enter sends, no switch: the model chooses the format, without a model the first format that takes text as written).
 */
export type OrderInputLayout = 'full' | 'bar';
