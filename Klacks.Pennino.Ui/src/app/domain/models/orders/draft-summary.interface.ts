// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { DraftState } from './draft-state.type';

export interface DraftSummary {
  readonly id: string;
  readonly round: number;
  readonly state: DraftState;
  readonly createdUtc: string;
  readonly previewAvailable: boolean;
}
