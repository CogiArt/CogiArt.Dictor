// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Guard for the token of an external AI tool (MCP): the token card of Klacks.Common creates, shows once and lists the tokens (the
 * library's own guard spec keeps that entry away from storage, cookies and the console), so no Pennino production file takes anything
 * of the library's MCP entry but the card and the token of its public address: no data or page service, no created-token type. No
 * Pennino file about the access for tools touches browser storage, the history or the address, or logs. The connection snippets in
 * Pennino's language files carry a variable or a placeholder where the token goes, never a token.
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
const MCP_ENTRY_IMPORT = /import\s*\{([^}]*)\}\s*from\s*'@klacks\/common\/mcp'/g;
const ALLOWED_NAMES: readonly string[] = ['KcMcpTokenCardComponent', 'KC_MCP_PUBLIC_BASE_URL'];
const MCP_FILE = /(?:^|\/)mcp[-./]|\/mcp\//;
const BROWSER_MEMORY: readonly { name: string; pattern: RegExp }[] = [
  { name: 'localStorage', pattern: /\blocalStorage\b/ },
  { name: 'sessionStorage', pattern: /\bsessionStorage\b/ },
  { name: 'indexedDB', pattern: /\bindexedDB\b/ },
  { name: 'document.cookie', pattern: /\bdocument\s*\.\s*cookie\b/ },
  { name: 'history', pattern: /\bhistory\s*\.\s*(?:state|pushState|replaceState)\b/ },
  { name: 'location', pattern: /\b(?:window\s*\.\s*)?location\s*\.\s*(?:href|hash|search|assign|replace)\b/ },
  { name: 'console', pattern: /\bconsole\s*\./ },
];
const MCP_TEXT_KEY = /^(?:settings\.mcp\.|mcp-settings\.)/;
const TOKEN_SHAPE = /pennino_mcp_[A-Za-z0-9_-]{4,}/;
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

export const isMcpFile = (path: string): boolean => MCP_FILE.test(toPosix(path));
export const mcpEntryNamesBeyondTheCard = (source: string): string[] =>
  [...source.matchAll(MCP_ENTRY_IMPORT)]
    .flatMap((match) => match[1].split(','))
    .map((name) => name.trim())
    .filter((name) => name.length > 0 && !ALLOWED_NAMES.includes(name));
export const browserMemoryIn = (source: string): string[] => BROWSER_MEMORY.filter(({ pattern }) => pattern.test(source)).map(({ name }) => name);
export const tokensInTexts = (texts: Readonly<Record<string, unknown>>): string[] =>
  Object.entries(texts)
    .filter(([key, text]) => MCP_TEXT_KEY.test(key) && typeof text === 'string' && TOKEN_SHAPE.test(text))
    .map(([key]) => key);

describe('the token of an external AI tool', () => {
  const files = collectFiles(join(UI_ROOT, 'src'), isProduction, BUILD_OUTPUT_FOLDERS).map((file) => ({
    path: toPosix(relative(UI_ROOT, file)),
    source: readFileSync(file, 'utf8'),
  }));
  const catalogues = CORE_LANGUAGES.map((language) => ({
    language,
    texts: JSON.parse(readFileSync(join(I18N_FOLDER, `${language}.json`), 'utf8')) as Record<string, unknown>,
  }));

  describe('rule', () => {
    it('finds names of the MCP entry beyond the card and its address', () => {
      expect(mcpEntryNamesBeyondTheCard("import { KcMcpTokenCardComponent } from '@klacks/common/mcp';")).toEqual([]);
      expect(mcpEntryNamesBeyondTheCard("import { KC_MCP_PUBLIC_BASE_URL, DataMcpService } from '@klacks/common/mcp';")).toEqual([
        'DataMcpService',
      ]);
      expect(mcpEntryNamesBeyondTheCard("import { CreatedMcpToken } from '@klacks/common/mcp';")).toEqual(['CreatedMcpToken']);
      expect(mcpEntryNamesBeyondTheCard("import { DataMcpService } from '@klacks/common/llm';")).toEqual([]);
    });

    it('finds the files about the access for tools and the browser memory', () => {
      expect(isMcpFile('src/app/presentation/workplace/settings/mcp-settings.component.ts')).toBe(true);
      expect(isMcpFile('src/app/domain/constants/mcp.constants.ts')).toBe(true);
      expect(isMcpFile('src/app/presentation/workplace/settings/profile-settings.component.ts')).toBe(false);
      expect(browserMemoryIn('localStorage.setItem("k", token); history.pushState({ token }, "")')).toEqual(['localStorage', 'history']);
      expect(browserMemoryIn('console.log(token)')).toEqual(['console']);
      expect(browserMemoryIn('const shown = this.tokens();')).toEqual([]);
    });

    it('finds a token in a text', () => {
      expect(tokensInTexts({ 'settings.mcp.code-command': 'Bearer pennino_mcp_AbCdEfGh' })).toEqual(['settings.mcp.code-command']);
      expect(tokensInTexts({ 'mcp-settings.intro': 'Bearer pennino_mcp_AbCdEfGh' })).toEqual(['mcp-settings.intro']);
      expect(tokensInTexts({ 'settings.mcp.code-key': 'name it PENNINO_MCP_KEY' })).toEqual([]);
    });
  });

  it('scans the app', () => {
    expect(files.map((file) => file.path)).toContain(KNOWN_FILE);
    expect(files.filter((file) => isMcpFile(file.path)).length).toBeGreaterThan(0);
  });

  it('takes nothing of the library MCP entry but the token card and its public address', () => {
    const offenders = files
      .map((file) => ({ path: file.path, names: mcpEntryNamesBeyondTheCard(file.source) }))
      .filter((file) => file.names.length > 0)
      .map((file) => `${file.path}: ${file.names.join(', ')}`);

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

  it.each([...CORE_LANGUAGES])('puts a variable where the token goes in the connection snippets of %s, never a token', (language) => {
    const texts = catalogues.find((catalogue) => catalogue.language === language)?.texts ?? {};

    expect(tokensInTexts(texts)).toEqual([]);
    expect(texts[CODE_COMMAND_KEY]).toContain(CODE_VARIABLE);
    expect(texts[DESKTOP_CONFIG_KEY]).toContain(DESKTOP_VARIABLE);
  });
});
