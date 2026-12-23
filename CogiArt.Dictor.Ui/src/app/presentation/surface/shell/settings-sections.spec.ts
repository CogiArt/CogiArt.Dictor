// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import de from '../../../../assets/i18n/de.json';
import { NAV_PAGES } from './nav-pages.constants';
import { FRAME_SETTINGS_SECTIONS } from './settings-sections.constants';

describe('the settings sections named to the frame', () => {
  it('have ids no page has, as the shell contract asks', () => {
    const ids = [...NAV_PAGES.map((page) => page.id), ...FRAME_SETTINGS_SECTIONS.map((section) => section.id)];

    expect(new Set(ids).size).toBe(ids.length);
    expect(ids.every((id) => /^[a-z0-9][a-z0-9-]{0,39}$/.test(id))).toBe(true);
  });

  it('carry texts that exist', () => {
    const texts = de as Record<string, string>;

    expect(FRAME_SETTINGS_SECTIONS.filter((section) => !texts[section.labelKey])).toEqual([]);
  });
});
