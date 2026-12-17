// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Limits of the attachments of one message, mirrored from the API (Domain/Constants/AttachmentLimits.cs): 5 files, 10 MB each,
 * and the extensions Pennino reads (PDF with a text layer, Word .docx, text and Markdown). The API checks the content again; these
 * checks only spare the owner a useless upload. ATTACHMENT_FIELD is the multipart field of the files.
 */
export const MAX_ATTACHMENTS = 5;
export const MAX_ATTACHMENT_BYTES = 10 * 1024 * 1024;
export const ATTACHMENT_EXTENSIONS: readonly string[] = ['.pdf', '.docx', '.txt', '.md'];
export const ATTACHMENT_ACCEPT = ATTACHMENT_EXTENSIONS.join(',');
export const ATTACHMENT_FIELD = 'files';
