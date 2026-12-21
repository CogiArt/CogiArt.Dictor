// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { MarkdownBlockKind } from './markdown-block-kind.type';

export interface MarkdownBlock {
  readonly kind: MarkdownBlockKind;
  readonly level: number;
  readonly lines: readonly string[];
}
