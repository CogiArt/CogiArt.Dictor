// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { importProvidersFrom } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { kcTranslateLoader, KcNotifier, provideKlacksCommon } from '@klacks/common/core';
import { KC_MCP_PUBLIC_BASE_URL, McpSettings } from '@klacks/common/mcp';
import { TranslateLoader, TranslateModule, TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { PENNINO_APP_NAME, PENNINO_STORAGE_PREFIX } from '../../../domain/constants/klacks-common.constants';
import { MCP_ENDPOINT_URL, MCP_PUBLIC_BASE_URL } from '../../../domain/constants/mcp.constants';
import { CORE_LANGUAGES } from '../../../domain/constants/ui-languages.constants';
import { BundledTranslateLoader } from '../../../testing/bundled-translate-loader.testing';
import { McpSettingsComponent } from './mcp-settings.component';

const SETTINGS: McpSettings = {
  route: '/mcp',
  serverName: 'klacks-pennino',
  tokenPrefix: 'pennino_mcp_',
  scopes: ['own-orders', 'all-orders'],
  defaultScope: 'own-orders',
  tokenLifetimeDays: 90,
  maxActiveTokensPerOwner: 10,
};

describe('McpSettingsComponent', () => {
  let fixture: ComponentFixture<McpSettingsComponent>;
  let http: HttpTestingController;
  const notifier: KcNotifier = { error: vi.fn() };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const query = (selector: string): HTMLElement | null => element().querySelector(selector);
  const text = (selector: string): string => query(selector)?.textContent?.replace(/\s+/g, ' ').trim() ?? '';

  const create = async (): Promise<void> => {
    await firstValueFrom(TestBed.inject(TranslateService).use('en'));
    fixture = TestBed.createComponent(McpSettingsComponent);
    fixture.detectChanges();
    http.expectOne((request) => request.url.endsWith('/mcp/settings')).flush(SETTINGS);
    http.expectOne((request) => request.url.endsWith('/mcp/tokens')).flush([]);
    fixture.detectChanges();
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [McpSettingsComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideKlacksCommon({
          storagePrefix: PENNINO_STORAGE_PREFIX,
          appName: PENNINO_APP_NAME,
          supportedLanguages: CORE_LANGUAGES,
          notifier,
        }),
        importProvidersFrom(
          TranslateModule.forRoot({
            loader: { provide: TranslateLoader, useFactory: () => kcTranslateLoader(new BundledTranslateLoader()) },
          }),
        ),
        { provide: KC_MCP_PUBLIC_BASE_URL, useValue: MCP_PUBLIC_BASE_URL },
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    TestBed.resetTestingModule();
  });

  it('shows the token card of Klacks.Common with Pennino\'s words for what a tool can do and who receives the data', async () => {
    await create();

    expect(text('#mcp-title')).toBe('External AI tools (MCP)');
    expect(query('kc-mcp-token-card')).not.toBeNull();
    expect(text('#kc-mcp-intro')).toContain('create and read drafts and revise the orders it created with this token');
    expect(text('#kc-mcp-intro')).toContain('can revise only its own');
    expect(text('#kc-mcp-intro')).toContain('at most 10 writing rounds per hour');
    expect(text('#kc-mcp-intro')).toContain('never release, file, discard or send anything');
    expect(text('#kc-mcp-intro')).toContain('own-orders');
    expect(text('#kc-mcp-intro')).toContain('all-orders');
    expect(text('#kc-mcp-privacy')).toContain('(for Claude: Anthropic)');
  });

  it('gives the card the fixed local address, so its examples name Pennino\'s MCP route', async () => {
    await create();

    expect(text('#kc-mcp-snippet-json')).toContain(MCP_ENDPOINT_URL);
    expect(text('#kc-mcp-snippet-json')).toContain('klacks-pennino');
    expect(query('#kc-mcp-insecure-address')).toBeNull();
  });

  it('keeps Pennino\'s instructions for Claude Code and Claude Desktop with a variable, never a token', async () => {
    await create();

    const code = text('#mcp-connect-code-command');
    const desktop = query('#mcp-connect-desktop-config')?.textContent ?? '';
    expect(text('#mcp-connect-address')).toBe(MCP_ENDPOINT_URL);
    expect(code).toBe(`claude mcp add --transport http pennino ${MCP_ENDPOINT_URL} --header 'Authorization: Bearer \${PENNINO_MCP_KEY}'`);
    expect(desktop).toContain(`"args": ["mcp-remote", "${MCP_ENDPOINT_URL}", "--header", "Authorization:\${PENNINO_MCP}"],`);
    expect(`${code}${desktop}`).not.toMatch(/pennino_mcp_[A-Za-z0-9_-]{4,}/);
    expect(MCP_ENDPOINT_URL).toBe('http://127.0.0.1:5090/mcp');
    expect(text('#mcp-connect-local-only')).toContain('ChatGPT and claude.ai cannot connect');
    expect(text('#mcp-connect-loopback')).toContain('Use 127.0.0.1, not localhost');
  });

  it('shows no raw key of its own texts', async () => {
    await create();

    expect(text('#settings-mcp')).not.toMatch(/\b(?:settings\.mcp|mcp-settings)\.[a-z-]+/);
  });
});
