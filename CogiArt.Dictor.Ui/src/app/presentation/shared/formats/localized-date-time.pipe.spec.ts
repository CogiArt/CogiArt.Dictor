// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { LocalizedDateTimePipe } from './localized-date-time.pipe';

describe('LocalizedDateTimePipe', () => {
  const instant = new Date(2026, 11, 22, 9, 0).toISOString();

  it('writes date and time as the language does', () => {
    const pipe = new LocalizedDateTimePipe();

    expect(pipe.transform(instant, 'de')).toBe('22.12.2026, 09:00');
    expect(pipe.transform(instant, 'en')).toContain('12/22/2026');
  });
});
