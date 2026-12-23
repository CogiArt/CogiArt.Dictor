// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * A point in time in the form of the user's language, date and time with two digits each.
 * @param value - The instant as an ISO string
 * @param language - The language of the interface
 */
import { Pipe, PipeTransform } from '@angular/core';

const DATE_TIME_PARTS: Intl.DateTimeFormatOptions = { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit' };

@Pipe({ name: 'localizedDateTime' })
export class LocalizedDateTimePipe implements PipeTransform {
  transform(value: string, language: string): string {
    return new Intl.DateTimeFormat(language, DATE_TIME_PARTS).format(new Date(value));
  }
}
