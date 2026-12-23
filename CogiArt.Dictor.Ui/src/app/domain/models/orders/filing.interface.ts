// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { DraftFormat } from './draft-format.type';

export interface Filing {
  readonly id: string;
  readonly draftId: string;
  readonly orderId: string;
  readonly subject: string;
  readonly fileName: string;
  readonly sha256: string;
  readonly sizeBytes: number;
  readonly filedUtc: string;
  readonly templateKey: string;
  readonly format: DraftFormat;
  readonly excerpt: string | null;
}
