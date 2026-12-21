// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Guard: text colours never use the pale decorative theme tokens, which fall far below the WCAG AA text ratio of 4.5:1.
 * Scans every non-spec .scss, .css, .html and .ts file under src/app for the forbidden tokens.
 * @param APP_ROOT - Folder src/app, found relative to this spec
 * @param FORBIDDEN_TOKENS - Custom properties that must not appear in the app, each with the reason
 */
import { readdirSync, readFileSync } from 'fs';
import { dirname, join, relative } from 'path';
import { fileURLToPath } from 'url';

interface SourceEntry {
  path: string;
  content: string;
}

const APP_ROOT = dirname(fileURLToPath(import.meta.url));
const SCANNED_EXTENSIONS = ['.scss', '.css', '.html', '.ts'];
const SPEC_SUFFIX = '.spec.ts';
const FORBIDDEN_TOKENS: { token: string; reason: string }[] = [
  { token: '--colorMuted', reason: 'pale decorative colour (#b6b6c3 in most themes), far below the 4.5:1 text contrast' },
  { token: '--colorSubHeadline', reason: 'pale decorative colour, deliberately not a text token' },
];

const scanForbiddenTokens = (entries: SourceEntry[]): string[] =>
  entries.flatMap((entry) =>
    FORBIDDEN_TOKENS.filter(({ token }) => entry.content.includes(token)).map(
      ({ token, reason }) => `${entry.path}: ${token} (${reason}); use --colorInactive or --colorLabel for text`,
    ),
  );

const listSourceFiles = (directory: string): string[] =>
  readdirSync(directory, { withFileTypes: true }).flatMap((item) => {
    const path = join(directory, item.name);
    if (item.isDirectory()) return listSourceFiles(path);
    const scanned = SCANNED_EXTENSIONS.some((extension) => item.name.endsWith(extension)) && !item.name.endsWith(SPEC_SUFFIX);
    return scanned ? [path] : [];
  });

describe('text colours use contrast-safe tokens', () => {
  it('finds a forbidden token in memory and ignores a contrast-safe one', () => {
    expect(scanForbiddenTokens([{ path: 'a.scss', content: '.a { color: var(--colorMuted); }' }])).toHaveLength(1);
    expect(scanForbiddenTokens([{ path: 'b.scss', content: '.a { color: var(--colorSubHeadline); }' }])).toHaveLength(1);
    expect(scanForbiddenTokens([{ path: 'c.scss', content: '.a { color: var(--colorInactive); }' }])).toEqual([]);
  });

  it('uses no pale decorative colour token anywhere under src/app', () => {
    const entries = listSourceFiles(APP_ROOT).map((path) => ({
      path: relative(APP_ROOT, path).split('\\').join('/'),
      content: readFileSync(path, 'utf8'),
    }));

    expect(entries.length).toBeGreaterThan(0);
    expect(scanForbiddenTokens(entries)).toEqual([]);
  });
});
