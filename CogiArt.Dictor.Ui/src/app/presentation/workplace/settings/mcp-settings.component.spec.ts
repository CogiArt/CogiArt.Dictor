// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { importProvidersFrom } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpHeaders } from '@angular/common/http';
import { KC_ERROR_HANDLED_BY_APP, kcTranslateLoader, KcNotifier, provideCogiArtCommon } from '@cogiart/common/core';
import { McpTokenStepUpService } from '../../../application/session/mcp-token-step-up.service';
import { KC_MCP_PUBLIC_BASE_URL, McpSettings } from '@cogiart/common/mcp';
import { TranslateLoader, TranslateModule, TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { DICTOR_APP_NAME, DICTOR_STORAGE_PREFIX } from '../../../domain/constants/cogiart-common.constants';
import { MCP_ENDPOINT_URL, MCP_PUBLIC_BASE_URL } from '../../../domain/constants/mcp.constants';
import { CORE_LANGUAGES } from '../../../domain/constants/ui-languages.constants';
import { BundledTranslateLoader } from '../../../testing/bundled-translate-loader.testing';
import { McpSettingsComponent } from './mcp-settings.component';

const SETTINGS: McpSettings = {
  route: '/mcp',
  serverName: 'cogiart-dictor',
  tokenPrefix: 'dictor_mcp_',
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

  const create = async (tokens: readonly object[] = []): Promise<void> => {
    await firstValueFrom(TestBed.inject(TranslateService).use('en'));
    fixture = TestBed.createComponent(McpSettingsComponent);
    fixture.detectChanges();
    http.expectOne((request) => request.url.endsWith('/mcp/settings')).flush(SETTINGS);
    http.expectOne((request) => request.url.endsWith('/mcp/tokens')).flush(tokens);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [McpSettingsComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideCogiArtCommon({
          storagePrefix: DICTOR_STORAGE_PREFIX,
          appName: DICTOR_APP_NAME,
          supportedLanguages: CORE_LANGUAGES,
          notifier,
        }),
        importProvidersFrom(
          TranslateModule.forRoot({
            loader: { provide: TranslateLoader, useFactory: () => kcTranslateLoader(new BundledTranslateLoader()) },
          }),
        ),
        { provide: KC_MCP_PUBLIC_BASE_URL, useValue: MCP_PUBLIC_BASE_URL },
        {
          provide: KC_ERROR_HANDLED_BY_APP,
          useFactory: () => {
            const stepUp = TestBed.inject(McpTokenStepUpService);
            return (error: unknown) => stepUp.handles(error);
          },
        },
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    TestBed.resetTestingModule();
  });

  it('shows the token card of CogiArt.Common with Dictor\'s words for what a tool can do and who receives the data', async () => {
    await create();

    expect(text('#mcp-title')).toBe('External AI tools (MCP)');
    expect(query('kc-mcp-token-card')).not.toBeNull();
    expect(text('#kc-mcp-intro')).toContain('create and read drafts and revise the orders it created with this access key');
    expect(text('#kc-mcp-intro')).toContain('can revise only its own');
    expect(text('#kc-mcp-intro')).toContain('at most 10 writing rounds per hour');
    expect(text('#kc-mcp-intro')).toContain('never release, file, discard or send anything');
    expect(text('#kc-mcp-intro')).toContain('Own orders only');
    expect(text('#kc-mcp-intro')).toContain('All orders');
    expect(text('#kc-mcp-privacy')).toContain('(for Claude: Anthropic)');
  });

  it('stands under a visible header that folds it', async () => {
    await create();

    expect(query('#mcp-title')!.classList).not.toContain('sr-only');
    query('#mcp-title button')!.click();
    fixture.detectChanges();
    expect(query('#settings-mcp-body')!.hasAttribute('hidden')).toBe(true);
  });

  it('gives the card the fixed local address, so its examples name Dictor\'s MCP route', async () => {
    await create();

    expect(text('#kc-mcp-snippet-json')).toContain(MCP_ENDPOINT_URL);
    expect(text('#kc-mcp-snippet-json')).toContain('cogiart-dictor');
    expect(query('#kc-mcp-insecure-address')).toBeNull();
  });

  it('keeps Dictor\'s instructions for Claude Code and Claude Desktop with a variable, never a token', async () => {
    await create();

    const code = text('#mcp-connect-code-command');
    const desktop = query('#mcp-connect-desktop-config')?.textContent ?? '';
    expect(text('#mcp-connect-address')).toBe(MCP_ENDPOINT_URL);
    expect(code).toBe(`claude mcp add --transport http dictor ${MCP_ENDPOINT_URL} --header 'Authorization: Bearer \${DICTOR_MCP_KEY}'`);
    expect(desktop).toContain(`"args": ["mcp-remote", "${MCP_ENDPOINT_URL}", "--header", "Authorization:\${DICTOR_MCP}"],`);
    expect(`${code}${desktop}`).not.toMatch(/dictor_mcp_[A-Za-z0-9_-]{4,}/);
    expect(MCP_ENDPOINT_URL).toBe('http://127.0.0.1:5090/mcp');
    expect(text('#mcp-connect-local-only')).toContain('ChatGPT and claude.ai cannot connect');
    expect(text('#mcp-connect-loopback')).toContain('Use 127.0.0.1, not localhost');
  });

  describe('for experts', () => {
    const token = (scope: string, state = 'Active'): object => ({
      id: `${scope}-${state}`,
      label: 'Laptop',
      prefix: 'dictor_mcp_ab',
      displaySuffix: 'wxyz',
      scope,
      state,
      createdUtc: '2026-12-01T10:00:00Z',
      expiresUtc: '2027-03-01T10:00:00Z',
      lastUsedUtc: null,
      revokedUtc: null,
    });
    const outside = (selector: string): void => expect(query(selector)?.closest('details')).toBeNull();

    it('folds the token card and the instructions away', async () => {
      await create();

      const details = query('details#settings-mcp-experts') as HTMLDetailsElement;
      expect(details.open).toBe(false);
      expect(text('#settings-mcp-experts > summary')).toBe('For experts: connect other AI tools');
      expect(details.querySelector('kc-mcp-token-card')).not.toBeNull();
      expect(details.querySelector('app-mcp-connect-instructions')).not.toBeNull();
    });

    it('says without unfolding that no access is active', async () => {
      await create([token('own-orders', 'Revoked')]);

      expect(text('#settings-mcp-active')).toBe('No access for AI tools is active.');
      outside('#settings-mcp-active');
      expect(query('#settings-mcp-active-all')).toBeNull();
    });

    it('says without unfolding how many are active and how many may read every order', async () => {
      await create([token('own-orders'), token('all-orders'), token('own-orders', 'Expired')]);

      expect(text('#settings-mcp-active')).toBe('Active accesses for AI tools: 2');
      expect(text('#settings-mcp-active-all')).toBe('Of these, able to read all orders: 1');
      outside('#settings-mcp-active');
      outside('#settings-mcp-active-all');
    });
  });

  it('shows no raw key of its own texts', async () => {
    await create();

    expect(text('#settings-mcp')).not.toMatch(/\b(?:settings\.mcp|mcp-settings)\.[a-z-]+/);
  });

  describe('a token creation that needs a fresh sign-in', () => {
    const createToken = (): void => {
      const label = query('#kc-mcp-label') as HTMLInputElement;
      label.value = 'Claude Code';
      label.dispatchEvent(new Event('input'));
      fixture.detectChanges();
      (query('#kc-mcp-create-button') as HTMLButtonElement).click();
      fixture.detectChanges();
    };

    const refuseFresh = (): void => {
      http
        .expectOne((request) => request.method === 'POST' && request.url.endsWith('/mcp/tokens'))
        .flush(null, { status: 403, statusText: 'Forbidden', headers: new HttpHeaders({ 'X-Kc-Fresh-Sign-In': 'required' }) });
      fixture.detectChanges();
    };

    it('opens Dictor\'s step-up panel instead of the card\'s generic error, and after the step-up says to create the token again', async () => {
      await create();
      createToken();
      refuseFresh();

      expect(query('#settings-mcp-step-up')).not.toBeNull();
      expect(text('#settings-mcp-step-up')).toContain('confirm once more that it is you');
      expect(text('#kc-mcp-error')).toBe('');
      http.expectOne((request) => request.method === 'GET' && request.url === '/api/session').flush({
        state: 'SignedIn',
        passwordMinLength: 12,
        passwordMaxLength: 128,
        setupCodeRequired: false,
        secondFactorRequired: true,
        serverMode: false,
      });
      fixture.detectChanges();
      expect(query('#kc-step-up-code')).not.toBeNull();

      const password = query('#kc-step-up-password') as HTMLInputElement;
      password.value = 'correct horse battery';
      password.dispatchEvent(new Event('input'));
      const code = query('#kc-step-up-code') as HTMLInputElement;
      code.value = '123456';
      code.dispatchEvent(new Event('input'));
      fixture.detectChanges();
      (query('#kc-step-up-submit') as HTMLButtonElement).click();
      const stepUp = http.expectOne((request) => request.url.endsWith('/session/step-up'));
      expect(stepUp.request.body).toEqual({ password: 'correct horse battery', code: '123456' });
      stepUp.flush(null, { status: 204, statusText: 'No Content' });
      fixture.detectChanges();

      expect(query('#settings-mcp-step-up')).toBeNull();
      expect(text('#settings-mcp-stepped-up')).toBe('Confirmed. Now create it.');
      await new Promise((done) => setTimeout(done));
      expect(document.activeElement?.id).toBe('kc-mcp-create-button');
    });

    it('leaves a refusal without the fresh sign-in header to the card', async () => {
      await create();
      createToken();
      http
        .expectOne((request) => request.method === 'POST' && request.url.endsWith('/mcp/tokens'))
        .flush(null, { status: 409, statusText: 'Conflict' });
      fixture.detectChanges();

      expect(query('#settings-mcp-step-up')).toBeNull();
      expect(text('#kc-mcp-error')).not.toBe('');
    });

    it('closes the panel on cancel without a step-up', async () => {
      await create();
      createToken();
      refuseFresh();
      http.expectOne((request) => request.url === '/api/session').flush({
        state: 'SignedIn',
        passwordMinLength: 12,
        passwordMaxLength: 128,
        setupCodeRequired: false,
        secondFactorRequired: false,
        serverMode: false,
      });
      fixture.detectChanges();
      expect(query('#kc-step-up-code')).toBeNull();

      (query('#settings-mcp-step-up .step-up-cancel') as HTMLButtonElement).click();
      fixture.detectChanges();

      expect(query('#settings-mcp-step-up')).toBeNull();
      expect(query('#settings-mcp-stepped-up')).toBeNull();
    });
  });
});