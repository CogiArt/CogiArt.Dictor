// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

export interface AttachmentCheck {
  readonly accepted: readonly File[];
  readonly errorKey: string | null;
  readonly fileName: string;
}
