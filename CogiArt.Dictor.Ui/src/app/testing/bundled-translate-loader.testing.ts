// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Translation loader for specs: returns the language files of src/assets/i18n at once (no HTTP request) over the texts of the bar
 * of CogiArt.Common (the app wins, as in kcTranslateLoader), German for a language without a file, so a spec can switch the language and
 * read the texts synchronously.
 */
import { TranslateLoader } from '@ngx-translate/core';
import { Observable, of } from 'rxjs';
import barDe from '@cogiart/common/bar/i18n/de.json';
import barEn from '@cogiart/common/bar/i18n/en.json';
import frameDe from '@cogiart/common/frame/i18n/de.json';
import frameEn from '@cogiart/common/frame/i18n/en.json';
import de from '../../assets/i18n/de.json';
import en from '../../assets/i18n/en.json';

const CATALOGUES: Readonly<Record<string, Record<string, string>>> = { de: { ...barDe, ...frameDe, ...de }, en: { ...barEn, ...frameEn, ...en } };

export class BundledTranslateLoader implements TranslateLoader {
  getTranslation(lang: string): Observable<Record<string, string>> {
    return of(CATALOGUES[lang] ?? CATALOGUES['de']);
  }
}
