// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The note above the PDF preview of a draft, per format: the preview is made by LibreOffice, not by Word, Excel or PowerPoint. A
 * Markdown draft has no PDF preview and no note.
 */
import { DraftFormat } from '../../../domain/models/orders/draft-format.type';

export const PREVIEW_NOTE_KEYS: Readonly<Record<DraftFormat, string | null>> = {
  Docx: 'draft.preview-not-word',
  Markdown: null,
  Xlsx: 'draft.preview-not-excel',
  Pptx: 'draft.preview-not-powerpoint',
};
