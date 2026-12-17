// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { DraftFormat } from './draft-format.type';
import { DraftState } from './draft-state.type';

export interface DraftSummary {
  readonly id: string;
  readonly round: number;
  readonly state: DraftState;
  readonly createdUtc: string;
  readonly templateKey: string;
  readonly format: DraftFormat;
  readonly previewAvailable: boolean;
}
