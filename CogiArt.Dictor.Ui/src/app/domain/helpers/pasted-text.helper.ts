// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Reads the marks of pasted text out of a stored text for the screen. Only a whole block in exactly the known form is taken apart;
 * everything else stays as it is written. The stored text is not changed.
 * @param text - A text as the server holds it
 */
import { PASTED_NOTICE, PASTED_OPEN_MARK, pastedCloseMark } from '../constants/pasted-text.constants';
import { TextPart } from '../models/orders/text-part.interface';

export function splitPastedText(text: string): readonly TextPart[] {
  const lines = text.split(/\r?\n/);
  const parts: TextPart[] = [];
  let plainFrom = 0;
  for (let index = 0; index < lines.length; index++) {
    const code = PASTED_OPEN_MARK.exec(lines[index])?.[1];
    if (code === undefined) continue;
    const end = lines.indexOf(pastedCloseMark(code), index + 1);
    if (end === -1) continue;
    if (index > plainFrom) parts.push({ pasted: false, text: lines.slice(plainFrom, index).join('\n') });
    const body = lines.slice(index + 1, end);
    parts.push({ pasted: true, text: (body[0] === PASTED_NOTICE ? body.slice(1) : body).join('\n') });
    plainFrom = end + 1;
    index = end;
  }
  if (parts.length === 0) return [{ pasted: false, text }];
  if (plainFrom < lines.length) parts.push({ pasted: false, text: lines.slice(plainFrom).join('\n') });
  return parts;
}

/** Whether a text is nothing but an opening mark: an order title is the first line of its text. */
export function isPastedOpenMark(text: string): boolean {
  return PASTED_OPEN_MARK.test(text);
}
