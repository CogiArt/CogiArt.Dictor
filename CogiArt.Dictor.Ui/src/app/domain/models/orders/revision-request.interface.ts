// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

export interface RevisionRequest {
  readonly text: string;
  readonly confirmInsertedValues?: boolean;
}
