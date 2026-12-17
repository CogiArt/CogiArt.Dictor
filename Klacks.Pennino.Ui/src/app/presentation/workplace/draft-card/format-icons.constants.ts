// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The file symbol shown in the format chip of a draft: a Word page, an Excel page or a text page for Markdown.
 */
import { faFileExcel, faFileLines, faFileWord, IconDefinition } from '@fortawesome/free-solid-svg-icons';
import { DraftFormat } from '../../../domain/models/orders/draft-format.type';

export const FORMAT_ICONS: Readonly<Record<DraftFormat, IconDefinition>> = {
  Docx: faFileWord,
  Markdown: faFileLines,
  Xlsx: faFileExcel,
};
