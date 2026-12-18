// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { readFileSync } from 'fs';
import { dirname, join, resolve } from 'path';
import { fileURLToPath } from 'url';
import { missingRequiredAppKeys } from '@klacks/common/core';
import { LLM_REQUIRED_APP_KEYS } from '@klacks/common/llm';
import { CORE_LANGUAGES } from './domain/constants/ui-languages.constants';

const I18N_FOLDER = resolve(dirname(fileURLToPath(import.meta.url)), '..', 'assets', 'i18n');
const TASK_LABEL_KEYS: readonly string[] = ['settings.ai.task.writing'];

const load = (language: string): Record<string, string> =>
  JSON.parse(readFileSync(join(I18N_FOLDER, `${language}.json`), 'utf8')) as Record<string, string>;

describe('LLM area texts in Pennino wording', () => {
  it.each([...CORE_LANGUAGES])('has every key the LLM area of Klacks.Common requires from the app in %s', (language) => {
    expect(missingRequiredAppKeys(load(language), LLM_REQUIRED_APP_KEYS)).toEqual([]);
  });

  it.each([...CORE_LANGUAGES])('names the task Pennino labels itself (writing; the speech post-processing uses the library label) in %s', (language) => {
    expect(missingRequiredAppKeys(load(language), TASK_LABEL_KEYS)).toEqual([]);
  });

  it.each([...CORE_LANGUAGES])('says Pennino, never another app, in the required texts in %s', (language) => {
    const texts = load(language);
    const foreign = LLM_REQUIRED_APP_KEYS.filter((key) => /\b(?:Distill|Klacks|Klacksy|Fundus)\b/.test(String(texts[key])));
    expect(foreign).toEqual([]);
  });
});
