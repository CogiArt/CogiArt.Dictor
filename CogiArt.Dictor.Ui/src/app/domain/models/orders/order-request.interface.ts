// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

export interface OrderRequest {
  readonly text: string;
  readonly verbatim: boolean;
  readonly templateKey: string | null;
}
