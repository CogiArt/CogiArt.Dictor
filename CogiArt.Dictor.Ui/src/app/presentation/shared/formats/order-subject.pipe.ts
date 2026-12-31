// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * An order's title for the screen: a title that is only the opening mark of pasted text is replaced by the given words.
 * @param subject - The stored title
 * @param pastedLabel - The translated name of pasted text
 */
import { Pipe, PipeTransform } from '@angular/core';
import { isPastedOpenMark } from '../../../domain/helpers/pasted-text.helper';

@Pipe({ name: 'orderSubject' })
export class OrderSubjectPipe implements PipeTransform {
  transform(subject: string | null | undefined, pastedLabel: string): string {
    if (!subject) return '';
    return isPastedOpenMark(subject) ? pastedLabel : subject;
  }
}
