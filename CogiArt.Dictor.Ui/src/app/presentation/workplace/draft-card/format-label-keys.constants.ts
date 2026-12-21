// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { DraftFormat } from '../../../domain/models/orders/draft-format.type';

export const FORMAT_LABEL_KEYS: Readonly<Record<DraftFormat, string>> = {
  Docx: 'draft.format-docx',
  Markdown: 'draft.format-markdown',
  Xlsx: 'draft.format-xlsx',
  Pptx: 'draft.format-pptx',
};
