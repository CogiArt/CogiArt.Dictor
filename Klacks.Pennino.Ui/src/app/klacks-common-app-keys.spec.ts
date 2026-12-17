// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { missingAppKeys } from '@klacks/common/appearance';
import { missingRequiredAppKeys } from '@klacks/common/core';
import { SPEECH_REQUIRED_APP_KEYS } from '@klacks/common/speech';
import de from '../assets/i18n/de.json';
import en from '../assets/i18n/en.json';

describe('texts Klacks.Common needs from Pennino', () => {
  it.each([
    ['de', de],
    ['en', en],
  ])('are all in the %s language file for the appearance card', (_language, texts) => {
    expect(missingAppKeys(texts)).toEqual([]);
  });

  it.each([
    ['de', de],
    ['en', en],
  ])('are all in the %s language file for the speech cards', (_language, texts) => {
    expect(missingRequiredAppKeys(texts, SPEECH_REQUIRED_APP_KEYS)).toEqual([]);
  });
});
