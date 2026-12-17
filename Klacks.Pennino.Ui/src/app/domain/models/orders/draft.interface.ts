// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { ComposeWarning } from './compose-warning.type';
import { ComposedBy } from './composed-by.type';
import { DraftState } from './draft-state.type';

export interface Draft {
  readonly id: string;
  readonly orderId: string;
  readonly round: number;
  readonly state: DraftState;
  readonly createdUtc: string;
  readonly composedBy: ComposedBy;
  readonly composeWarning: ComposeWarning;
  readonly subject: string;
  readonly salutation: string;
  readonly closing: string;
  readonly body: string;
  readonly sha256: string;
  readonly sizeBytes: number;
  readonly previewAvailable: boolean;
  readonly filingId: string | null;
}
