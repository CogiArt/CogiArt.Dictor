// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Guard: every secret field that is not the Pennino sign-in, setup or password change (the API key of the model) keeps password managers
 * away, so the browser never fills the owner's sign-in password into it and Save never sends that password to a model provider. The
 * password change is exempt because its fields are the Pennino password (current-password / new-password).
 */
import { readFileSync } from 'fs';
import { dirname, join, relative } from 'path';
import { fileURLToPath } from 'url';
import { BUILD_OUTPUT_FOLDERS, collectFiles } from './testing/source-files.testing';

const APP_ROOT = dirname(fileURLToPath(import.meta.url));
const TEMPLATE_EXTENSION = '.html';
const toPosix = (value: string): string => value.split('\\').join('/');
const SIGN_IN_FORMS: readonly string[] = [
  'presentation/auth/login/login.component.html',
  'presentation/auth/setup/setup.component.html',
  'presentation/workplace/settings/password-change.component.html',
];
const KNOWN_SECRET_FIELD_TEMPLATE = 'presentation/workplace/settings/settings.component.html';
const TAGS = /<input\b[^>]*>/gis;
const RAW_PASSWORD_FIELD = /\btype\s*=\s*["']password["']|\[type\]\s*=/i;
const NO_AUTOFILL = /\bappNoAutofill\b/;
const RULE =
  'Every secret field that is not the Pennino sign-in or setup (an API key) must keep password managers away: a raw ' +
  'type="password" input (or one whose [type] is bound) carries appNoAutofill. Do not add the field to the sign-in list unless ' +
  'it really is the Pennino password.';

const templates = (): string[] =>
  collectFiles(APP_ROOT, (path) => path.endsWith(TEMPLATE_EXTENSION), BUILD_OUTPUT_FOLDERS).map((path) =>
    toPosix(relative(APP_ROOT, path)),
  );

function offendersIn(source: string): string[] {
  return Array.from(source.matchAll(TAGS))
    .map(([tag]) => tag)
    .filter((tag) => RAW_PASSWORD_FIELD.test(tag) && !NO_AUTOFILL.test(tag))
    .map((tag) => tag.replace(/\s+/g, ' '));
}

describe('secret fields outside the sign-in keep password managers away', () => {
  describe('rule', () => {
    it('flags a raw password input without the directive', () => {
      expect(offendersIn('<input type="password" id="a" />')).toHaveLength(1);
      expect(offendersIn('<input [type]="kind()" />')).toHaveLength(1);
    });

    it('accepts the marked forms and ignores other inputs', () => {
      expect(offendersIn('<input\n type="password" appNoAutofill />')).toEqual([]);
      expect(offendersIn('<input [type]="kind()" appNoAutofill />')).toEqual([]);
      expect(offendersIn('<input type="text" id="a" />')).toEqual([]);
    });
  });

  it('knows the exempt sign-in forms and the template of the model key', () => {
    const found = templates();
    for (const form of [...SIGN_IN_FORMS, KNOWN_SECRET_FIELD_TEMPLATE]) expect(found).toContain(form);
  });

  it('marks every secret field that is not a sign-in form', () => {
    const offenders = templates()
      .filter((path) => !SIGN_IN_FORMS.includes(path))
      .flatMap((path) => offendersIn(readFileSync(join(APP_ROOT, path), 'utf8')).map((tag) => `${path}: ${tag}`));

    expect({ offenders, rule: RULE }).toEqual({ offenders: [], rule: RULE });
  });
});
