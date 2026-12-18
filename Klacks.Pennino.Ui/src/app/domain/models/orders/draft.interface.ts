// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { ComposedBy } from './composed-by.type';
import { DraftFields } from './draft-fields.interface';
import { DraftFormat } from './draft-format.type';
import { DraftState } from './draft-state.type';

export interface Draft {
  readonly id: string;
  readonly orderId: string;
  readonly round: number;
  readonly state: DraftState;
  readonly createdUtc: string;
  readonly composedBy: ComposedBy;
  readonly templateKey: string;
  readonly format: DraftFormat;
  readonly subject: string;
  readonly fields: DraftFields;
  readonly body: string;
  readonly sha256: string;
  readonly sizeBytes: number;
  readonly previewAvailable: boolean;
  readonly filingId: string | null;
  readonly placeholders: readonly string[];
  readonly insertedValues: boolean;
}
