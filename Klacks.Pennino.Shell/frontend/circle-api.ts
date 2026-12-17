// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import type { CircleState } from './circle-state.js';

/**
 * The function the circle page offers the shell as window.penninoCircle (called through a fixed evaluated script).
 */
export interface CircleApi {
  setState(state: CircleState): void;
}
