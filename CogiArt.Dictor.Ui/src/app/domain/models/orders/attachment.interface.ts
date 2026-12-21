// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { AttachmentKind } from './attachment-kind.type';

export interface Attachment {
  readonly id: string;
  readonly fileName: string;
  readonly kind: AttachmentKind;
  readonly sizeBytes: number;
  readonly truncated: boolean;
}
