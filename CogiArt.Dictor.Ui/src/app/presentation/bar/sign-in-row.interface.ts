// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

export interface SignInRow {
  readonly key: string;
  readonly name: string | null;
  readonly command: 'source' | 'window' | null;
}
