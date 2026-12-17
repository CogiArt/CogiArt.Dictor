// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { missingAppKeys } from '@klacks/common/appearance';
import de from '../assets/i18n/de.json';
import en from '../assets/i18n/en.json';

describe('texts Klacks.Common needs from Pennino', () => {
  it.each([
    ['de', de],
    ['en', en],
  ])('are all in the %s language file', (_language, texts) => {
    expect(missingAppKeys(texts)).toEqual([]);
  });
});
