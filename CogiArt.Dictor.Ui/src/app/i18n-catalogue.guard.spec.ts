// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Guard for the language files of the four core languages (German, English, French, Italian) in src/assets/i18n: one file per core language and
 * no other, the keys of German in every file, sorted keys, no empty text, the placeholders of English in every language, German
 * in Swiss spelling (no "ß") and with du, every key written in the code exists, and every key the API sends (names of the letter
 * templates and of the two LLM tasks Dictor declares) exists. Keys are always written out in full in code (never built from pieces), so the scan
 * sees all of them.
 */
import { readdirSync, readFileSync } from 'fs';
import { dirname, join, relative, resolve } from 'path';
import { fileURLToPath } from 'url';
import { CORE_LANGUAGES } from './domain/constants/ui-languages.constants';
import { BUILD_OUTPUT_FOLDERS, collectFiles } from './testing/source-files.testing';

const APP_ROOT = dirname(fileURLToPath(import.meta.url));
const UI_ROOT = resolve(APP_ROOT, '..', '..');
const I18N_FOLDER = join(UI_ROOT, 'src', 'assets', 'i18n');
const JSON_EXTENSION = '.json';
const KNOWN_FILE = 'src/app/app.config.ts';
const KEY_PREFIXES: readonly string[] = [
  'bar', 'common', 'draft', 'drafts', 'errors', 'filed', 'footer', 'header', 'help', 'imprint', 'language', 'licence', 'login', 'nav',
  'new-order', 'orders', 'overview', 'panel', 'privacy', 'settings', 'setup', 'templates', 'theme', 'window',
];
const API_KEYS: readonly string[] = [
  'templates.letter.name',
  'templates.letter.description',
  'templates.offer.name',
  'templates.offer.description',
  'templates.note.name',
  'templates.note.description',
  'templates.markdown.name',
  'templates.markdown.description',
  'settings.ai.task.writing',
];
const PLACEHOLDER = /\{\{\s*([A-Za-z0-9_]+)\s*\}\}/g;
const QUOTED = /(['"`])([a-z][a-z0-9-]*(?:\.[a-z0-9-]+)+)\1/g;
const FORMAL_ADDRESS = /\b(?:Sie|Ihnen|Ihr|Ihre|Ihren|Ihrem|Ihrer|Ihres)\b/;
const LANGUAGES: string[] = [...CORE_LANGUAGES];
const INTERNAL_NAME = /Klacks/;
const COMPANY_NAME = 'Klacks Software';
const COMPANY_KEY = 'imprint.contact-address';

type Catalogue = Record<string, unknown>;

const toPosix = (value: string): string => value.split('\\').join('/');
const load = (language: string): Catalogue =>
  JSON.parse(readFileSync(join(I18N_FOLDER, `${language}${JSON_EXTENSION}`), 'utf8')) as Catalogue;
const placeholders = (text: string): string[] => [...text.matchAll(PLACEHOLDER)].map((match) => match[1]).sort();

export function keysInSource(source: string): string[] {
  return [...source.matchAll(QUOTED)]
    .map((match) => match[2])
    .filter((key) => KEY_PREFIXES.includes(key.split('.')[0]));
}

describe('i18n catalogue', () => {
  const catalogues = new Map<string, Catalogue>(LANGUAGES.map((language) => [language, load(language)]));
  const catalogue = (language: string): Catalogue => catalogues.get(language) ?? {};
  const de = catalogue('de');
  const en = catalogue('en');

  describe('rule', () => {
    it('finds full keys with a known prefix in templates and code, not file names or other dotted strings', () => {
      expect(keysInSource(`{{ 'draft.title' | translate }} this.translate.instant("errors.generic")`)).toEqual([
        'draft.title',
        'errors.generic',
      ]);
      expect(keysInSource(`import x from './a.service'; const url = 'api.example.com';`)).toEqual([]);
    });

    it('extracts placeholders and recognises the formal address', () => {
      expect(placeholders('Noch {{seconds}} s, Code {{ code }}')).toEqual(['code', 'seconds']);
      expect(FORMAL_ADDRESS.test('Bitte geben Sie das Passwort ein')).toBe(true);
      expect(FORMAL_ADDRESS.test('Gib dein Passwort ein')).toBe(false);
    });
  });

  it('has one file per core language and no other file', () => {
    expect(readdirSync(I18N_FOLDER).sort()).toEqual(LANGUAGES.map((language) => `${language}${JSON_EXTENSION}`).sort());
  });

  it.each(LANGUAGES)('has the keys of German in %s', (language) => {
    expect(Object.keys(catalogue(language)).sort()).toEqual(Object.keys(de).sort());
  });

  it.each(LANGUAGES)('keeps the keys of %s sorted, so a diff stays readable', (language) => {
    const keys = Object.keys(catalogue(language));
    expect(keys).toEqual([...keys].sort());
  });

  it.each(LANGUAGES)('has a non-empty text for every key in %s and the placeholders of English', (language) => {
    const texts = catalogue(language);
    const problems = Object.keys(en).flatMap((key) => {
      const english = en[key];
      const text = texts[key];
      if (typeof english !== 'string' || typeof text !== 'string' || english.trim() === '' || text.trim() === '') {
        return [`${key}: empty or not a text`];
      }
      return placeholders(english).join() === placeholders(text).join() ? [] : [`${key}: placeholders differ`];
    });
    expect(problems).toEqual([]);
  });

  it.each(LANGUAGES)('names no speech product in %s, only the company of the imprint', (language) => {
    const offenders = Object.entries(catalogue(language))
      .filter(([key, text]) => {
        if (typeof text !== 'string') return false;
        return INTERNAL_NAME.test(key === COMPANY_KEY ? text.replace(COMPANY_NAME, '') : text);
      })
      .map(([key]) => key);
    expect(offenders).toEqual([]);
  });

  it('writes German in Swiss spelling and with du', () => {
    const problems = Object.entries(de)
      .filter(([, text]) => typeof text === 'string' && (text.includes('ß') || FORMAL_ADDRESS.test(text)))
      .map(([key]) => key);
    expect(problems).toEqual([]);
  });

  it.each([
    ['de', 'E-Mail oder Text'],
    ['en', 'E-mail or text'],
    ['fr', 'E-mail ou texte'],
    ['it', 'E-mail o testo'],
  ])('calls the plain text kind in %s by what it is, not only a ticket', (language, name) => {
    expect(catalogue(language)['templates.markdown.name']).toBe(name);
  });

  it('knows every key the API sends', () => {
    expect(API_KEYS.filter((key) => !(key in de) || !(key in en))).toEqual([]);
  });

  it('knows every key the code uses', () => {
    const files = collectFiles(
      join(UI_ROOT, 'src', 'app'),
      (path) => (path.endsWith('.ts') || path.endsWith('.html')) && !path.endsWith('.spec.ts'),
      BUILD_OUTPUT_FOLDERS,
    );
    expect(files.map((file) => toPosix(relative(UI_ROOT, file)))).toContain(KNOWN_FILE);
    const missing = files.flatMap((file) =>
      keysInSource(readFileSync(file, 'utf8'))
        .filter((key) => !(key in en))
        .map((key) => `${toPosix(relative(UI_ROOT, file))}: ${key}`),
    );
    expect(missing).toEqual([]);
  });
});
