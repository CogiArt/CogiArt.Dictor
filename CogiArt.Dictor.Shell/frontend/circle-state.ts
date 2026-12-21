// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * What the circle shows, set by the shell (`circle.rs`, `CircleState::page_name`): idle, opening the bar, server unreachable.
 */
export type CircleState = 'idle' | 'opening' | 'unreachable';
