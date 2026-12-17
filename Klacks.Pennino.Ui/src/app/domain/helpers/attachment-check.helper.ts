// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Adds files to the attachments of a message after the checks the API also makes (extension, size, count): files that pass are
 * appended in their order, the first refused file stops the adding and names the reason (i18n key) and the file. A file already in the
 * list (same name, size and date) is not added twice.
 * @param current - The attachments so far
 * @param added - The files the owner picked or dropped
 */
import { ATTACHMENT_EXTENSIONS, MAX_ATTACHMENT_BYTES, MAX_ATTACHMENTS } from '../constants/attachment-limits.constants';
import { AttachmentCheck } from '../models/orders/attachment-check.interface';

const sameFile = (one: File, other: File): boolean =>
  one.name === other.name && one.size === other.size && one.lastModified === other.lastModified;

function extensionOf(name: string): string {
  const dot = name.lastIndexOf('.');
  return dot < 0 ? '' : name.slice(dot).toLowerCase();
}

export function addAttachments(current: readonly File[], added: readonly File[]): AttachmentCheck {
  const accepted = [...current];
  for (const file of added) {
    if (accepted.some((existing) => sameFile(existing, file))) continue;
    if (!ATTACHMENT_EXTENSIONS.includes(extensionOf(file.name))) {
      return { accepted, errorKey: 'window.attach-wrong-type', fileName: file.name };
    }
    if (file.size > MAX_ATTACHMENT_BYTES) return { accepted, errorKey: 'window.attach-too-large', fileName: file.name };
    if (accepted.length >= MAX_ATTACHMENTS) return { accepted, errorKey: 'window.attach-too-many', fileName: file.name };
    accepted.push(file);
  }
  return { accepted, errorKey: null, fileName: '' };
}
