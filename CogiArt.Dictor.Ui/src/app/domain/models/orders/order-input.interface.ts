// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

export interface OrderInput {
  readonly text: string;
  readonly verbatim: boolean;
  readonly templateKey: string | null;
  readonly files: readonly File[];
}
