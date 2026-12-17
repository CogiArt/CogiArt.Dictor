// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Guard for the one-time key of an external AI tool (MCP): the API shows it once, in the answer to creating it, and the page holds it
 * only in the dialog that created it. The field plainKey is named in exactly three production files (the answer interface and the
 * dialog's class and template); the type that carries it (McpKeyCreated) is named only in the model, the data service, the page
 * service and the dialog, and no other file about the access for tools reads a created key or keeps one in a signal. No file about
 * the access for tools touches browser storage, the history or the address, or logs. The dialog never toasts, navigates, opens a
 * window, shares, sets the title or hands anything to the card through an output; it shows the key only as the text of an element
 * (never in an attribute, never bound with "as") and sets it to null when it closes and when it is destroyed. The connection
 * snippets in the language files carry a variable or a placeholder where the key goes, never a key.
 */
import { readFileSync } from 'fs';
import { dirname, join, relative, resolve } from 'path';
import { fileURLToPath } from 'url';
import { CORE_LANGUAGES } from './domain/constants/ui-languages.constants';
import { BUILD_OUTPUT_FOLDERS, collectFiles } from './testing/source-files.testing';

const APP_ROOT = dirname(fileURLToPath(import.meta.url));
const UI_ROOT = resolve(APP_ROOT, '..', '..');
const I18N_FOLDER = join(UI_ROOT, 'src', 'assets', 'i18n');
const KNOWN_FILE = 'src/app/app.config.ts';
const KEY_FIELD = /\bplainKey\b/;
const DIALOG_CLASS = 'src/app/presentation/workplace/settings/mcp-key-dialog.component.ts';
const DIALOG_TEMPLATE = 'src/app/presentation/workplace/settings/mcp-key-dialog.component.html';
const KEY_ANSWER = 'src/app/domain/models/mcp/mcp-key-created.interface.ts';
const ALLOWED_FILES: readonly string[] = [DIALOG_CLASS, DIALOG_TEMPLATE, KEY_ANSWER];
const MCP_FILE = /(?:^|\/)(?:mcp|data-mcp|create-mcp)(?:[-./]|$)|\/mcp\/|mcp-[a-z-]+\.(?:ts|html|scss)$/;
const KEY_TYPES = /\bMcpKeyCreated\b/;
const KEY_TYPE_FILES: readonly string[] = [
  KEY_ANSWER,
  'src/app/infrastructure/api/data-mcp.service.ts',
  'src/app/application/mcp/mcp-keys.service.ts',
  DIALOG_CLASS,
];
const STRING_LITERAL = /'(?:[^'\\\n]|\\.)*'|"(?:[^"\\\n]|\\.)*"|`(?:[^`\\]|\\.)*`/g;
const KEY_ACCESS_OUTSIDE: readonly { name: string; pattern: RegExp }[] = [
  { name: 'a created key read', pattern: /\.\s*plainKey\b|\bplainKey\s*:/ },
  { name: 'a created key in a signal', pattern: /\bsignal\s*<\s*McpKeyCreated\b/ },
];
const BROWSER_MEMORY: readonly { name: string; pattern: RegExp }[] = [
  { name: 'localStorage', pattern: /\blocalStorage\b/ },
  { name: 'sessionStorage', pattern: /\bsessionStorage\b/ },
  { name: 'indexedDB', pattern: /\bindexedDB\b/ },
  { name: 'document.cookie', pattern: /\bdocument\s*\.\s*cookie\b/ },
  { name: 'history', pattern: /\bhistory\s*\.\s*(?:state|pushState|replaceState)\b/ },
  { name: 'location', pattern: /\b(?:window\s*\.\s*)?location\s*\.\s*(?:href|hash|search|assign|replace)\b/ },
  { name: 'console', pattern: /\bconsole\s*\./ },
];
const DIALOG_FORBIDDEN: readonly { name: string; pattern: RegExp }[] = [
  { name: 'a toast', pattern: /\bToastService\b|\.show(?:Success|Error|Info)\s*\(/ },
  { name: 'the router', pattern: /\bRouter\b|\.navigate(?:ByUrl)?\s*\(/ },
  { name: 'a value handed to the card', pattern: /\.\s*emit\s*\(\s*[^)\s]/ },
  { name: 'the document title', pattern: /\bdocument\s*\.\s*title\b|\bTitle\b/ },
  { name: 'a new window', pattern: /\bwindow\s*\.\s*open\s*\(/ },
  { name: 'sharing', pattern: /\bnavigator\s*\.\s*share\s*\(/ },
];
const ELEMENT_TEXT = />\s*\{\{\s*plainKey\(\)\s*\}\}\s*</g;
const NULL_CHECK = /@if\s*\(\s*plainKey\(\)\s*!==\s*null\s*\)/g;
const CLEARED = /\bplainKey\s*\.\s*set\s*\(\s*null\s*\)/g;
const MINIMUM_CLEARINGS = 2;
const ON_DESTROY = /\bonDestroy\b|\bngOnDestroy\b/;
const MCP_TEXT_KEY = /^settings\.mcp\./;
const KEY_SHAPE = /pennino_mcp_[A-Za-z0-9_-]{4,}/;
const CODE_COMMAND_KEY = 'settings.mcp.code-command';
const DESKTOP_CONFIG_KEY = 'settings.mcp.desktop-config';
const CODE_VARIABLE = '${PENNINO_MCP_KEY}';
const DESKTOP_VARIABLE = '${PENNINO_MCP}';

const toPosix = (value: string): string => value.split('\\').join('/');
const isProduction = (path: string): boolean =>
  (path.endsWith('.ts') || path.endsWith('.html')) &&
  !path.endsWith('.spec.ts') &&
  !path.endsWith('.testing.ts') &&
  !path.endsWith('.d.ts') &&
  !toPosix(path).includes('/testing/');

export const namesPlainKey = (source: string): boolean => KEY_FIELD.test(source);
export const isMcpFile = (path: string): boolean => MCP_FILE.test(toPosix(path));
export const browserMemoryIn = (source: string): string[] => BROWSER_MEMORY.filter(({ pattern }) => pattern.test(source)).map(({ name }) => name);
export const forbiddenInDialog = (source: string): string[] => DIALOG_FORBIDDEN.filter(({ pattern }) => pattern.test(source)).map(({ name }) => name);
export const templateLinesNotShowingAsText = (template: string): string[] =>
  template
    .replace(ELEMENT_TEXT, '><')
    .replace(NULL_CHECK, '')
    .split('\n')
    .filter((line) => KEY_FIELD.test(line))
    .map((line) => line.trim());
export const namesKeyType = (source: string): boolean => KEY_TYPES.test(source);
export const keyAccessOutsideTheDialog = (source: string): string[] => {
  const code = source.replace(STRING_LITERAL, "''");
  return KEY_ACCESS_OUTSIDE.filter(({ pattern }) => pattern.test(code)).map(({ name }) => name);
};
export const clearingsIn = (source: string): number => source.match(CLEARED)?.length ?? 0;
export const keysInTexts = (texts: Readonly<Record<string, unknown>>): string[] =>
  Object.entries(texts)
    .filter(([key, text]) => MCP_TEXT_KEY.test(key) && typeof text === 'string' && KEY_SHAPE.test(text))
    .map(([key]) => key);

describe('the one-time key of an external AI tool', () => {
  const files = collectFiles(join(UI_ROOT, 'src'), isProduction, BUILD_OUTPUT_FOLDERS).map((file) => ({
    path: toPosix(relative(UI_ROOT, file)),
    source: readFileSync(file, 'utf8'),
  }));
  const sourceOf = (path: string): string => files.find((file) => file.path === path)?.source ?? '';
  const catalogues = CORE_LANGUAGES.map((language) => ({
    language,
    texts: JSON.parse(readFileSync(join(I18N_FOLDER, `${language}.json`), 'utf8')) as Record<string, unknown>,
  }));

  describe('rule', () => {
    it('finds the field, the files about the access for tools and the browser memory', () => {
      expect(namesPlainKey('const x = created.plainKey;')).toBe(true);
      expect(namesPlainKey('const plainKeys = 1;')).toBe(false);
      expect(isMcpFile('src/app/presentation/workplace/settings/mcp-key-dialog.component.ts')).toBe(true);
      expect(isMcpFile('src/app/presentation/workplace/settings/mcp-settings.component.html')).toBe(true);
      expect(isMcpFile('src/app/infrastructure/api/data-mcp.service.ts')).toBe(true);
      expect(isMcpFile('src/app/application/mcp/mcp-keys.service.ts')).toBe(true);
      expect(isMcpFile('src/app/domain/constants/mcp.constants.ts')).toBe(true);
      expect(isMcpFile('src/app/presentation/workplace/settings/profile-settings.component.ts')).toBe(false);
      expect(browserMemoryIn('localStorage.setItem("k", key); history.pushState({ key }, "")')).toEqual(['localStorage', 'history']);
      expect(browserMemoryIn('window.location.hash = key')).toEqual(['location']);
      expect(browserMemoryIn('console.log(key)')).toEqual(['console']);
      expect(browserMemoryIn('const stored = this.keys();')).toEqual([]);
    });

    it('finds what the dialog must not do', () => {
      expect(forbiddenInDialog('this.toast.showSuccess(this.plainKey())')).toEqual(['a toast']);
      expect(forbiddenInDialog('this.router.navigate(["x", key])')).toEqual(['the router']);
      expect(forbiddenInDialog('this.keyCreated.emit(answer)')).toEqual(['a value handed to the card']);
      expect(forbiddenInDialog('this.keyCreated.emit()')).toEqual([]);
      expect(forbiddenInDialog('document.title = key')).toEqual(['the document title']);
      expect(forbiddenInDialog('private readonly title = inject(Title);')).toEqual(['the document title']);
      expect(forbiddenInDialog('window.open("x?" + key)')).toEqual(['a new window']);
      expect(forbiddenInDialog('navigator.share({ text: key })')).toEqual(['sharing']);
    });

    it('lets the template show the key only as the text of an element', () => {
      expect(templateLinesNotShowingAsText('<code>{{ plainKey() }}</code>\n@if (plainKey() !== null) {')).toEqual([]);
      expect(templateLinesNotShowingAsText('<code [attr.aria-label]="plainKey()"></code>')).toHaveLength(1);
      expect(templateLinesNotShowingAsText('<input [value]="plainKey()" />')).toHaveLength(1);
      expect(templateLinesNotShowingAsText('<code title="{{ plainKey() }}">x</code>')).toHaveLength(1);
      expect(templateLinesNotShowingAsText('@if (plainKey(); as shown) {')).toHaveLength(1);
    });

    it('keeps a created key out of the other files and finds a key in a text', () => {
      expect(namesKeyType('import { McpKeyCreated } from "x";')).toBe(true);
      expect(namesKeyType('McpKeyCreatedList')).toBe(false);
      expect(keyAccessOutsideTheDialog('const k = answer.plainKey;')).toEqual(['a created key read']);
      expect(keyAccessOutsideTheDialog('readonly last = signal<McpKeyCreated | null>(null);')).toEqual(['a created key in a signal']);
      expect(keyAccessOutsideTheDialog("const text = 'settings.mcp.created-title';")).toEqual([]);
      expect(keysInTexts({ 'settings.mcp.code-command': 'Bearer pennino_mcp_AbCdEfGh' })).toEqual(['settings.mcp.code-command']);
      expect(keysInTexts({ 'settings.mcp.code-key': 'name it PENNINO_MCP_KEY' })).toEqual([]);
    });

    it('counts the places that set the key to null', () => {
      expect(clearingsIn('this.plainKey.set(null); this.plainKey.set( null );')).toBe(MINIMUM_CLEARINGS);
      expect(clearingsIn('this.plainKey.set(value)')).toBe(0);
    });
  });

  it('scans the app', () => {
    expect(files.map((file) => file.path)).toContain(KNOWN_FILE);
    expect(files.filter((file) => isMcpFile(file.path)).length).toBeGreaterThan(0);
  });

  it('names plainKey only in the answer interface and in the dialog that creates the key', () => {
    const named = files.filter((file) => namesPlainKey(file.source)).map((file) => file.path);

    expect(named.sort()).toEqual([...ALLOWED_FILES].sort());
  });

  it('names the type that carries the key only in the model, the data service, the page service and the dialog', () => {
    const named = files.filter((file) => namesKeyType(file.source)).map((file) => file.path);

    expect(named.filter((path) => !KEY_TYPE_FILES.includes(path))).toEqual([]);
    expect(named).toContain(KEY_ANSWER);
  });

  it('lets no other file about the access for tools read a created key or keep one in a signal', () => {
    const offenders = files
      .filter((file) => isMcpFile(file.path) && !KEY_TYPE_FILES.includes(file.path))
      .map((file) => ({ path: file.path, found: keyAccessOutsideTheDialog(file.source) }))
      .filter((file) => file.found.length > 0)
      .map((file) => `${file.path}: ${file.found.join(', ')}`);

    expect(offenders).toEqual([]);
  });

  it('keeps every file about the access for tools away from browser storage, the history, the address and the log', () => {
    const offenders = files
      .filter((file) => isMcpFile(file.path))
      .map((file) => ({ path: file.path, found: browserMemoryIn(file.source) }))
      .filter((file) => file.found.length > 0)
      .map((file) => `${file.path}: ${file.found.join(', ')}`);

    expect(offenders).toEqual([]);
  });

  it('keeps the dialog from toasting, navigating and handing anything to the card', () => {
    expect(sourceOf(DIALOG_CLASS)).not.toBe('');
    expect(forbiddenInDialog(sourceOf(DIALOG_CLASS))).toEqual([]);
  });

  it('shows the key in the template only as the text of an element, never in an attribute', () => {
    expect(sourceOf(DIALOG_TEMPLATE)).not.toBe('');
    expect(templateLinesNotShowingAsText(sourceOf(DIALOG_TEMPLATE))).toEqual([]);
  });

  it('sets the key to null when the dialog closes and when it is destroyed', () => {
    const source = sourceOf(DIALOG_CLASS);

    expect(clearingsIn(source)).toBeGreaterThanOrEqual(MINIMUM_CLEARINGS);
    expect(ON_DESTROY.test(source)).toBe(true);
  });

  it.each([...CORE_LANGUAGES])('puts a variable where the key goes in the connection snippets of %s, never a key', (language) => {
    const texts = catalogues.find((catalogue) => catalogue.language === language)?.texts ?? {};

    expect(keysInTexts(texts)).toEqual([]);
    expect(texts[CODE_COMMAND_KEY]).toContain(CODE_VARIABLE);
    expect(texts[DESKTOP_CONFIG_KEY]).toContain(DESKTOP_VARIABLE);
  });
});
