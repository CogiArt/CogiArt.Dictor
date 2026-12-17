// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

export interface Filing {
  readonly id: string;
  readonly draftId: string;
  readonly orderId: string;
  readonly subject: string;
  readonly fileName: string;
  readonly sha256: string;
  readonly sizeBytes: number;
  readonly filedUtc: string;
}
