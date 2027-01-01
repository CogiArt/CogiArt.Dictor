// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Guard for the cookie-only session: the session lives in the HttpOnly cookie of the API. Production code never sets an
 * Authorization header, never names a token, never touches sessionStorage, IndexedDB or document.cookie, and never uses localStorage.
 * The one browser store is the preference store of CogiArt.Common (compiled into Dictor from the submodule, scanned here too), under
 * Dictor's prefix: the theme and the language (copies of the server values), and since the speech area (F3, 2026-12-17) the speech
 * input preferences of this device (microphone id and name, speech pause, talk mode; since the voice, S2, the speech interruption
 * switch "barge-in", on or off), the library's key conversation-notice, which explanations are open, and where the bar dock stands and whether it is folded, and
 * the library's key signed-out-by-person (one fixed word: the person signed out on a page), which Dictor never writes. None of them is
 * a secret or a session; they are per device by design (the microphone differs per computer). The one file that names the bearer
 * header is the connection example of the MCP token card of CogiArt.Common: it builds the text the owner copies into an AI tool, with
 * the placeholder <TOKEN> in place of a token, and sends nothing. CogiArt.Common uses sessionStorage three times, for this window and
 * without a secret: the reload after an update keeps which addresses it has just loaded in full (address and time), so it cannot loop,
 * and the sign-in at the house keeps the path of the page the owner wanted until the way back, and nothing of the answer; the
 * page that loads a new version by itself keeps the paths of the main scripts it tried, so it never loops.
 */
import { readFileSync } from 'fs';
import { dirname, join, relative, resolve } from 'path';
import { fileURLToPath } from 'url';
import { DICTOR_STORAGE_PREFIX } from './domain/constants/cogiart-common.constants';
import { BUILD_OUTPUT_FOLDERS, collectFiles } from './testing/source-files.testing';

const APP_ROOT = dirname(fileURLToPath(import.meta.url));
const UI_ROOT = resolve(APP_ROOT, '..', '..');
const KNOWN_FILE = 'src/app/app.config.ts';
const COMMON_UI_SOURCES = '../common/CogiArt.Common/CogiArt.Common.Ui/src';
const PREFERENCE_STORE = `${COMMON_UI_SOURCES}/core/preference-storage.service.ts`;
const STORAGE_KEY_TYPE = `${COMMON_UI_SOURCES}/core/kc-storage-key.type.ts`;
const MCP_SNIPPET_HELPER = `${COMMON_UI_SOURCES}/mcp/shared/mcp-connection-snippets.helper.ts`;
const RELOAD_SERVICE = `${COMMON_UI_SOURCES}/reload/kc-reload-after-update.service.ts`;
// Without this mark a server that keeps answering with a new script name would load the page again and again.
const PAGE_UPDATE = `${COMMON_UI_SOURCES}/core/page-update/kc-page-update.service.ts`;
const PAGE_UPDATE_CONSTANTS = `${COMMON_UI_SOURCES}/core/page-update/kc-page-update.constants.ts`;
const HOUSE_WANTED_PAGE = `${COMMON_UI_SOURCES}/house-return/kc-house-wanted-page.helper.ts`;
const SESSION_STORAGE_FILES: readonly string[] = [RELOAD_SERVICE, HOUSE_WANTED_PAGE, PAGE_UPDATE];
const SESSION_STORAGE_ONLY = ['sessionStorage'];
const STORAGE_KEY_UNION = /=\s*([^;]+);/;
const ALLOWED_STORAGE_KEYS: readonly string[] = [
  'dictor.language',
  'dictor.theme',
  'dictor.audio-input-device',
  'dictor.audio-input-label',
  'dictor.speech-pause-ms',
  'dictor.talk-mode',
  'dictor.conversation-notice',
  'dictor.barge-in',
  'dictor.expandedExplanations',
  'dictor.assistant-bar-offset',
  'dictor.assistant-bar-collapsed',
  'dictor.signed-out-by-person',
];
const COMMON_FOLDERS_SKIPPED: readonly string[] = [...BUILD_OUTPUT_FOLDERS, 'test-host', 'testing', 'guards'];

const FORBIDDEN: readonly { name: string; pattern: RegExp }[] = [
  { name: 'Authorization header', pattern: /['"`]Authorization['"`]\s*[:,)]|\bAuthorization\s*:/ },
  { name: 'Bearer scheme', pattern: /['"`]Bearer\s/ },
  { name: 'token name', pattern: /\b(?:access|refresh|id|auth|session|bearer)[_-]?token\b/i },
  { name: 'sessionStorage', pattern: /\bsessionStorage\b/ },
  { name: 'IndexedDB', pattern: /\bindexedDB\b/ },
  { name: 'document.cookie', pattern: /\bdocument\s*\.\s*cookie\b/ },
];
const LOCAL_STORAGE = /\blocalStorage\b/;

const toPosix = (value: string): string => value.split('\\').join('/');
const isProductionTypeScript = (path: string): boolean =>
  path.endsWith('.ts') && !path.endsWith('.spec.ts') && !path.endsWith('.testing.ts') && !path.endsWith('.d.ts') &&
  !toPosix(path).includes('/testing/');

function findForbidden(source: string): string[] {
  return FORBIDDEN.filter(({ pattern }) => pattern.test(source)).map(({ name }) => name);
}

describe('cookie-only session', () => {
  const files = [
    ...collectFiles(join(UI_ROOT, 'src'), isProductionTypeScript, BUILD_OUTPUT_FOLDERS),
    ...collectFiles(join(UI_ROOT, COMMON_UI_SOURCES), isProductionTypeScript, COMMON_FOLDERS_SKIPPED),
  ].map((file) => ({
    path: toPosix(relative(UI_ROOT, file)),
    source: readFileSync(file, 'utf8'),
  }));

  describe('rule', () => {
    it('flags a bearer header, token names, session storage, IndexedDB and document.cookie', () => {
      expect(findForbidden('headers: { Authorization: `Bearer ${t}` }')).toEqual(['Authorization header', 'Bearer scheme']);
      expect(findForbidden("headers.set('Authorization', v)")).toEqual(['Authorization header']);
      expect(findForbidden('const accessToken = x;')).toEqual(['token name']);
      expect(findForbidden("store('refresh_token', v)")).toEqual(['token name']);
      expect(findForbidden('sessionStorage.setItem(k, v)')).toEqual(['sessionStorage']);
      expect(findForbidden('window.indexedDB.open(n)')).toEqual(['IndexedDB']);
      expect(findForbidden('const c = document.cookie;')).toEqual(['document.cookie']);
    });

    it('does not flag the session service or the request header', () => {
      expect(findForbidden('this.session.markSignedOut();')).toEqual([]);
      expect(findForbidden("headers: { 'X-Dictor-Request': '1' }")).toEqual([]);
    });
  });

  it('scans the app and the CogiArt.Common sources', () => {
    expect(files.map((file) => file.path)).toContain(KNOWN_FILE);
    expect(files.map((file) => file.path)).toContain(PREFERENCE_STORE);
  });

  it('never sets an Authorization header, names a token or touches other browser storage', () => {
    const offenders = files
      .map((file) => ({ path: file.path, found: findForbidden(file.source) }))
      .filter((file) => file.found.length > 0 && file.path !== MCP_SNIPPET_HELPER)
      .filter((file) => !(SESSION_STORAGE_FILES.includes(file.path) && file.found.join() === SESSION_STORAGE_ONLY.join()))
      .map((file) => `${file.path}: ${file.found.join(', ')}`);
    expect(offenders).toEqual([]);
  });

  it('lets only the MCP connection example name the bearer header, as text with the token placeholder', () => {
    const helper = files.find((file) => file.path === MCP_SNIPPET_HELPER);
    expect(helper?.source).toContain('<TOKEN>');
    expect(helper?.source).not.toMatch(/\bHttpClient\b|\bfetch\(|setHeader|headers\.set/);
  });

  it('lets the reload after an update keep its list of loaded addresses alone in sessionStorage', () => {
    const source = files.find((file) => file.path === RELOAD_SERVICE)?.source ?? '';
    const calls = [...source.matchAll(/sessionStorage\.(\w+)\(([^,)]+)/g)].map((match) => `${match[1]} ${match[2]}`);

    expect(source.match(/\bsessionStorage\b/g)).toHaveLength(calls.length);
    expect(calls.sort()).toEqual(['getItem KC_RELOAD_MARKS_KEY', 'setItem KC_RELOAD_MARKS_KEY']);
    expect(source).toContain('JSON.stringify({ ...this.marks(), [target]: Date.now() })');
  });

  it('lets the sign-in at the house keep the wanted page alone in sessionStorage', () => {
    const source = files.find((file) => file.path === HOUSE_WANTED_PAGE)?.source ?? '';
    const calls = [...source.matchAll(/sessionStorage\.(\w+)\(([^)]+)\)/g)].map((match) => `${match[1]} ${match[2]}`);

    expect(source.match(/\bsessionStorage\b/g)).toHaveLength(calls.length);
    expect(calls.sort()).toEqual(['getItem WANTED_KEY', 'removeItem WANTED_KEY', 'setItem WANTED_KEY, path']);
    expect(source).toContain('path.startsWith(KC_HOUSE_RETURN_PATH)');
  });

  it('lets the page that loads a new version keep only the paths of main scripts in sessionStorage', () => {
    const source = files.find((file) => file.path === PAGE_UPDATE)?.source ?? '';
    const calls = [...source.matchAll(/sessionStorage\.(\w+\([^;]*);/g)].map((match) => match[1]);

    expect(source.match(/\bsessionStorage\b/g)).toHaveLength(calls.length);
    expect(calls).toEqual([
      "getItem(KC_PAGE_UPDATE_TRIED_KEY) ?? '').split('\\n')",
      "setItem(KC_PAGE_UPDATE_TRIED_KEY, [...tried, found].join('\\n'))",
    ]);
    expect(source).toContain('this.reload(view, found.pathname)');
    expect(source.match(/this\.reload\(/g)).toHaveLength(1);
    expect(files.find((file) => file.path === PAGE_UPDATE_CONSTANTS)?.source).toContain("KC_PAGE_UPDATE_TRIED_KEY = 'kc-page-update-tried'");
  });

  it('uses localStorage only in the preference store of CogiArt.Common', () => {
    const offenders = files
      .filter((file) => file.path !== PREFERENCE_STORE && LOCAL_STORAGE.test(file.source))
      .map((file) => file.path);
    expect(offenders).toEqual([]);
  });

  it('stores only the language, the theme, the speech input preferences and that the person signed out, under the dictor. prefix', () => {
    const union = readFileSync(join(UI_ROOT, STORAGE_KEY_TYPE), 'utf8').match(STORAGE_KEY_UNION)?.[1] ?? '';
    const keys = union
      .split('|')
      .map((part) => part.trim().replace(/['"]/g, ''))
      .filter((part) => part !== '')
      .map((part) => `${DICTOR_STORAGE_PREFIX}${part}`);

    expect(keys.sort()).toEqual([...ALLOWED_STORAGE_KEYS].sort());
  });
});
