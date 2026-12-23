// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { importProvidersFrom } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { KC_ERROR_HANDLED_BY_APP, kcTranslateLoader, KcNotifier, provideCogiArtCommon } from '@cogiart/common/core';
import { ActivatedRoute } from '@angular/router';
import { TranslateLoader, TranslateModule, TranslateService } from '@ngx-translate/core';
import { BehaviorSubject, firstValueFrom } from 'rxjs';
import { McpTokenStepUpService } from '../../../application/session/mcp-token-step-up.service';
import { DICTOR_APP_NAME, DICTOR_STORAGE_PREFIX } from '../../../domain/constants/cogiart-common.constants';
import { SETTINGS_APP_LINK_SECTION } from '../../../domain/constants/settings-sections.constants';
import { CORE_LANGUAGES } from '../../../domain/constants/ui-languages.constants';
import { BundledTranslateLoader } from '../../../testing/bundled-translate-loader.testing';
import { SettingsComponent } from './settings.component';

const STATUS_URL = '/api/app-link/source';
const PREVIEW_URL = '/api/app-link/source/preview';
const APPLY_URL = '/api/app-link/source/apply';
const REFRESH_URL = '/api/app-link/source/refresh';
const SOURCE = { sourceName: 'Example Source', sourceAddress: 'https://source.example.com/' };
const CHECKED = '2026-12-22T16:19:24.353277Z';

const entry = (providerId: string, providerName: string, kind: string) => ({ providerId, providerName, kind, baseUrl: null });
const notes = (...providers: object[]) => ({ providers, skippedModels: [], switchedOffModels: [], onlyAtSource: [], addressChanges: [] });
const status = (state: string, problem = 'None', shown: object | null = null) => ({
  state,
  ...(state === 'None' ? { sourceName: null, sourceAddress: null } : SOURCE),
  lastCheckUtc: state === 'None' ? null : CHECKED,
  lastSuccessUtc: state === 'Active' ? CHECKED : null,
  problem,
  notes: shown,
});

const provider = (changes: object = {}) => ({
  providerId: 'deepseek',
  providerName: 'DeepSeek',
  baseUrl: 'https://api.deepseek.com/v1/',
  apiVersion: 'v1',
  priority: 0,
  requiresApiKey: true,
  hasApiKey: false,
  isEnabled: false,
  keyUnreadable: false,
  isShared: false,
  ...changes,
});
const PRESETS = [provider(), provider({ providerId: 'ollama', providerName: 'Ollama (local)', baseUrl: 'http://localhost:11434/v1/', requiresApiKey: false })];
const SHARED = [provider({ hasApiKey: true, isEnabled: true, isShared: true })];

describe('SettingsComponent AI providers from another app', () => {
  let fixture: ComponentFixture<SettingsComponent>;
  let http: HttpTestingController;
  let fragment: BehaviorSubject<string | null>;
  const notifier: KcNotifier = { error: vi.fn() };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const find = (selector: string): HTMLElement | null => element().querySelector<HTMLElement>(selector);
  const text = (selector: string): string => find(selector)?.textContent?.trim().replace(/\s+/g, ' ') ?? '';
  const tile = (): HTMLElement => find('#settings-app-link')!;

  const settle = async (): Promise<void> => {
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();
  };

  const answer = async (method: string, url: string, body: unknown, options?: object): Promise<void> => {
    http.expectOne({ method, url }).flush(body as object, options);
    await settle();
  };

  const answerLists = async (providers: object[]): Promise<void> => {
    for (let round = 0; round < 3; round++) {
      for (const [url, body] of [['/api/llm/providers', providers], ['/api/llm/models', []], ['/api/llm/tasks', []]] as const) {
        http
          .match((request) => request.method === 'GET' && request.url === url)
          .filter((request) => !request.cancelled)
          .forEach((request) => request.flush(body as object[]));
      }
      await settle();
    }
  };

  const open = async (linkStatus: object, providers: object[] = PRESETS): Promise<void> => {
    await firstValueFrom(TestBed.inject(TranslateService).use('en'));
    fixture = TestBed.createComponent(SettingsComponent);
    await settle();
    await answer('GET', STATUS_URL, linkStatus);
    if ((linkStatus as { state: string }).state === 'Active' || (linkStatus as { state: string }).state === 'Preview') {
      await answer('POST', REFRESH_URL, linkStatus);
    }
    await answerLists(providers);
  };

  const type = async (code: string): Promise<void> => {
    (find('#kc-app-link-code-input') as HTMLInputElement).value = code;
    find('#kc-app-link-connect')!.click();
    await settle();
  };

  const refuseForFreshSignIn = async (url: string): Promise<void> => {
    http.expectOne({ method: 'POST', url }).flush(null, {
      status: 403,
      statusText: 'Forbidden',
      headers: { 'X-Kc-Fresh-Sign-In': 'required' },
    });
    await settle();
    http.match('/api/session/second-factor').filter((request) => !request.cancelled).forEach((request) => request.flush({ totpEnabled: false }));
    await settle();
  };

  beforeEach(() => {
    localStorage.clear();
    fragment = new BehaviorSubject<string | null>(null);
    TestBed.configureTestingModule({
      imports: [SettingsComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: ActivatedRoute, useValue: { fragment } },
        {
          provide: KC_ERROR_HANDLED_BY_APP,
          useFactory: () => {
            const stepUp = TestBed.inject(McpTokenStepUpService);
            return (error: unknown) => stepUp.handles(error);
          },
        },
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
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  it('places the card of CogiArt.Common inside the AI section', async () => {
    await open(status('None'), []);

    expect(find('kc-llm-settings-section#settings-ai #settings-app-link kc-app-link-source-card')).not.toBeNull();
    expect(tile().id).toBe(SETTINGS_APP_LINK_SECTION);
  });

  it('puts the card first and recommends it while no provider is entered', async () => {
    await open(status('None'));

    expect(find('.container-profilline > :first-child')).toBe(tile());
    expect(find('#settings-app-link-recommended')).not.toBeNull();
    expect(text('#settings-app-link-recommended')).toContain('never have to enter a key in Dictor');
  });

  it.each([
    ['a stored key', [provider({ hasApiKey: true })]],
    ['an enabled local provider', [provider({ requiresApiKey: false, isEnabled: true })]],
  ])('keeps the card first without recommending it with %s', async (_case, providers) => {
    await open(status('None'), providers);

    expect(find('.container-profilline > :first-child')).toBe(tile());
    expect(find('#settings-app-link-recommended')).toBeNull();
  });

  it('does not recommend the card when the IT locked the providers', async () => {
    await firstValueFrom(TestBed.inject(TranslateService).use('en'));
    fixture = TestBed.createComponent(SettingsComponent);
    await settle();
    await answer('GET', '/api/llm/administration', { providerSettingsLocked: true, allowKeyOverPlainHttp: false });
    await answer('GET', STATUS_URL, status('None'));
    await answerLists(PRESETS);

    expect(find('#settings-app-link-recommended')).toBeNull();
    expect(find('#kc-app-link-code-input')).toBeNull();
  });

  it('asks for a fresh sign-in in the card when connecting and when applying, and opens no token panel', async () => {
    await open(status('None'));
    await type('kc-link-code');
    await refuseForFreshSignIn(STATUS_URL);

    expect(find('#settings-app-link kc-step-up-form')).not.toBeNull();
    expect(TestBed.inject(McpTokenStepUpService).requested()).toBe(false);

    await type('kc-link-code');
    await answer('POST', STATUS_URL, status('Preview'));
    await answer('GET', PREVIEW_URL, { contentTag: 'tag-1', ...SOURCE, notes: notes(entry('deepseek', 'DeepSeek', 'Shared')) });
    find('#kc-app-link-apply')!.click();
    await settle();
    await refuseForFreshSignIn(APPLY_URL);

    expect(find('#settings-app-link kc-step-up-form')).not.toBeNull();
  });

  it('connects, previews and applies; the shared provider is then managed in the source', async () => {
    await open(status('None'));
    await type('kc-link-code');
    await answer('POST', STATUS_URL, status('Preview'));
    await answer('GET', PREVIEW_URL, { contentTag: 'tag-1', ...SOURCE, notes: notes(entry('deepseek', 'DeepSeek', 'Shared')) });

    expect(text('#settings-app-link')).toContain('DeepSeek');
    find('#kc-app-link-apply')!.click();
    await settle();
    expect(http.match({ method: 'POST', url: APPLY_URL }).map((request) => {
      expect(request.request.body).toEqual({ contentTag: 'tag-1' });
      request.flush(status('Active', 'None', notes(entry('deepseek', 'DeepSeek', 'Shared'))));
      return request;
    })).toHaveLength(1);
    await settle();
    await answerLists(SHARED);

    expect(find('#settings-app-link-recommended')).toBeNull();
    expect(text('.managed-note')).toBe('Managed in Example Source');
  });

  it('keeps the copy while the source is unreachable and says so', async () => {
    await open(status('Active', 'Unreachable', notes(entry('deepseek', 'DeepSeek', 'Shared'))), SHARED);

    expect(text('#settings-app-link .alert-warning')).toContain('Example Source could not be reached');
    expect(find('#settings-app-link-recommended')).toBeNull();
  });

  it('offers the preview when a provider waits for the owner', async () => {
    await open(status('Active', 'None', notes(entry('openai', 'OpenAI', 'AwaitsConfirmation'))), SHARED);

    find('#kc-app-link-show-preview')!.click();
    await settle();
    await answer('GET', PREVIEW_URL, { contentTag: 'tag-2', ...SOURCE, notes: notes(entry('openai', 'OpenAI', 'Replaces')) });

    expect(find('#kc-app-link-apply')).not.toBeNull();
  });

  it('after a revocation says so and recommends connecting again', async () => {
    await open(status('Revoked'));

    expect(text('#settings-app-link .alert-warning')).toContain('ended the connection');
    expect(find('#settings-app-link-recommended')).not.toBeNull();
    expect(find('#kc-app-link-code-input')).not.toBeNull();
  });

  it('scrolls to the card when opened with its fragment', async () => {
    const scrolled: Element[] = [];
    Object.defineProperty(Element.prototype, 'scrollIntoView', {
      value: function (this: Element) {
        scrolled.push(this);
      },
      configurable: true,
      writable: true,
    });
    await open(status('None'));

    fragment.next(SETTINGS_APP_LINK_SECTION);
    await settle();

    expect(scrolled.map((target) => target.id)).toContain(SETTINGS_APP_LINK_SECTION);
  });
});
