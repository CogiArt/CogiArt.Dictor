// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { importProvidersFrom } from '@angular/core';
import { KC_FRAME_OUTSIDE } from '@cogiart/common/frame';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { kcTranslateLoader, KcNotifier, provideCogiArtCommon } from '@cogiart/common/core';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { TranslateLoader, TranslateModule, TranslateService } from '@ngx-translate/core';
import { BehaviorSubject, firstValueFrom } from 'rxjs';
import { DICTOR_APP_NAME, DICTOR_STORAGE_PREFIX } from '../../../domain/constants/cogiart-common.constants';
import { CORE_LANGUAGES } from '../../../domain/constants/ui-languages.constants';
import { BundledTranslateLoader } from '../../../testing/bundled-translate-loader.testing';
import { SettingsComponent } from './settings.component';

const RAW_KEY = /\b(?:profile|theme|settings)\.[a-z-]+(?:\.[a-z-]+)?\b/;

describe('SettingsComponent', () => {
  let fixture: ComponentFixture<SettingsComponent>;
  const notifier: KcNotifier = { error: vi.fn() };
  let fragment: BehaviorSubject<string | null>;

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const text = (selector: string): string => element().querySelector(selector)?.textContent?.trim() ?? '';

  const render = async (language: string): Promise<void> => {
    await firstValueFrom(TestBed.inject(TranslateService).use(language));
    fixture = TestBed.createComponent(SettingsComponent);
    fixture.detectChanges();
  };

  beforeEach(() => {
    localStorage.clear();
    fragment = new BehaviorSubject<string | null>(null);
    TestBed.configureTestingModule({
      imports: [SettingsComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: ActivatedRoute, useValue: { fragment } },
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
  });

  it('stands under Dictor in the shared outline and points to the profile for theme and language', async () => {
    await render('de');

    expect(element().querySelector('#kc-section-all a')?.getAttribute('href')).toBe('/profile');
    expect(text('#kc-section-write h2')).toBe('Dictor');
    for (const inner of ['#settings-ai', '#settings-mcp', '#settings-speech #settings-dictation-card']) {
      expect(element().querySelector(`#kc-section-write ${inner}`), inner).not.toBeNull();
    }
  });

  it('shows the AI section of CogiArt.Common under its heading, before the external AI tools', async () => {
    await render('de');

    expect(text('#settings-ai-heading')).toBe('KI-Modelle');
    expect(element().querySelector('section.settings-ai kc-llm-settings-section#settings-ai')).not.toBeNull();
    expect(element().querySelector('#settings-model-title')).toBeNull();
    const order = [...element().querySelectorAll('app-profile-settings, kc-llm-settings-section, app-mcp-settings, app-security-settings, kc-appearance-card')].map((node) =>
      node.tagName.toLowerCase(),
    );
    expect(order).toEqual(['kc-llm-settings-section', 'app-mcp-settings']);
  });

  it('shows the speech tiles of CogiArt.Common (with the voice) and Dictor\'s dictation tile in the section Sprache', async () => {
    await render('de');

    expect(text('#settings-speech-heading')).toBe('Sprache');
    const tiles = [...element().querySelectorAll('#settings-speech-row > *')].map((tile) => tile.id);
    expect(tiles).toEqual([
      'settings-speech-card',
      'settings-dictation-card',
      'settings-glossary-card',
      'settings-microphone-card',
      'settings-voice-card',
    ]);
    expect(element().querySelector('#settings-speech > kc-speech-outage + #settings-speech-row, kc-speech-outage + #settings-speech-row')).not.toBeNull();
    expect(text('#settings-dictation-card h3')).toBe('Diktieren in Dictor');
    expect(element().querySelector('#dictation-windows-privacy')).toBeNull();
  });

  it.each([['de'], ['en']])('shows no raw key in the speech section in %s', async (language) => {
    await render(language);

    expect(text('#settings-dictation-card')).not.toMatch(RAW_KEY);
    expect(text('#settings-glossary-card')).not.toMatch(/\bsettings\.speech\./);
    expect(text('#settings-microphone-card')).not.toMatch(/\bsettings\.speech\./);
    expect(text('#settings-voice-card')).not.toMatch(/\b(?:settings\.speech|speech\.voice-error)\./);
  });
  it('scrolls the speech section into view when opened with its fragment (the hint of an unreachable speech service)', async () => {
    const scrolled: Element[] = [];
    const scrollIntoView = vi.fn(function (this: Element) {
      scrolled.push(this);
    });
    Object.defineProperty(Element.prototype, 'scrollIntoView', { value: scrollIntoView, configurable: true, writable: true });
    await render('de');
    expect(scrollIntoView).not.toHaveBeenCalled();

    fragment.next('settings-speech');
    fixture.detectChanges();
    await fixture.whenStable();

    expect(scrolled.map((target) => target.id)).toEqual(['settings-speech']);
    expect(element().querySelector('#settings-speech #settings-speech-card')).not.toBeNull();
  });

  it('folds every section and opens the one a link names before it scrolls there', async () => {
    await render('de');
    const hidden = (id: string): boolean => element().querySelector(id)!.hasAttribute('hidden');
    element().querySelector<HTMLButtonElement>('button.collapse-all')!.click();
    fixture.detectChanges();
    expect(['#settings-ai-body', '#settings-mcp-body', '#settings-speech-body'].map(hidden)).toEqual([true, true, true]);

    fragment.next('settings-mcp');
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(['#settings-ai-body', '#settings-mcp-body', '#settings-speech-body'].map(hidden)).toEqual([true, false, true]);

    fragment.next('settings-app-link');
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(hidden('#settings-ai-body')).toBe(false);
  });

  it.each([[false], [true]])('lets no card of a row set its own width or margin (framed: %s)', async (framed) => {
    if (framed) TestBed.configureTestingModule({ providers: [{ provide: KC_FRAME_OUTSIDE, useValue: { ownAddress: 'http://own.example', report: () => undefined, onAction: () => () => undefined, othersUnsaved: () => false, toast: () => undefined, confirm: () => Promise.resolve() } }] });
    await render('de');
    const cards = [...element().querySelectorAll('.container-profilline > *:not(kc-llm-providers-card, kc-llm-models-card, kc-llm-task-models-card, kc-llm-sync-log-card)')];
    const own = cards.filter((card) => !card.classList.contains('container-setting-small') && !card.closest('#settings-ai'));

    expect(cards.length).toBeGreaterThan(1);
    expect(own.map((card) => card.id || card.tagName)).toEqual([]);
    expect(element().querySelector('.container-profilline > .first, .container-profilline > .container-profile-small')).toBeNull();
  });

  it('inside a frame names the sections for what they hold, puts the access last and shows it read only', async () => {
    TestBed.configureTestingModule({ providers: [{ provide: KC_FRAME_OUTSIDE, useValue: { ownAddress: 'http://own.example', report: () => undefined, onAction: () => () => undefined, othersUnsaved: () => false, toast: () => undefined, confirm: () => Promise.resolve() } }] });
    await render('de');
    const http = TestBed.inject(HttpTestingController);
    http
      .expectOne((request) => request.method === 'GET' && request.url.endsWith('/mcp/tokens'))
      .flush([{ id: 't1', label: 'Laptop', state: 'Active', prefix: 'dictor_mcp_', displaySuffix: 'wxyz' }]);
    fixture.detectChanges();
    const opened = vi.spyOn(window, 'open').mockReturnValue(null);
    const card = element().querySelector<HTMLElement>('#settings-mcp-framed-card')!;

    expect([...element().querySelectorAll('.kc-sections-block kc-section-header button')].map((header) => header.textContent!.trim())).toEqual([
      'Modell pro Aufgabe',
      'Mikrofontest und Stimme',
      'Absender für Dokumente',
      'KI-Zugriff',
    ]);
    expect(text('#settings-dictation-card h3')).toBe('Diktieren');
    expect(card.querySelector('.token-name')!.textContent).toBe('Laptop');
    expect(card.textContent).not.toContain('wxyz');
    expect(card.querySelector('kc-own-page-note')).toBeNull();
    card.querySelector<HTMLButtonElement>('.token-revoke')!.click();
    expect(opened).toHaveBeenCalledWith('http://own.example/settings', '_blank', 'noopener,noreferrer');
    expect(element().querySelector('input[type=password]')).toBeNull();
    opened.mockRestore();
  });

  it.each([['de'], ['en'], ['fr'], ['it']])('keeps the configuration name of the smoothing service for the fold in %s', async (language) => {
    const translate = TestBed.inject(TranslateService);
    await firstValueFrom(translate.use(language));

    expect(translate.instant('settings.speech.cleanup.not-configured')).not.toContain('Speech:');
    expect(translate.instant('settings.speech.cleanup.not-configured-details')).toContain('Speech:CleanupUrl');
  });

  it('leaves to the frame’s shared page what the house carries, and keeps what only Dictor has', async () => {
    TestBed.configureTestingModule({ providers: [{ provide: KC_FRAME_OUTSIDE, useValue: { report: () => undefined, onAction: () => () => undefined, othersUnsaved: () => false, toast: () => undefined, confirm: () => Promise.resolve() } }] });
    await render('en');

    expect(element().querySelector('kc-speech-settings-card, kc-speech-glossary-card')).toBeNull();
    expect(element().querySelector('kc-speech-microphone-test-card')).not.toBeNull();
    expect(element().querySelector('kc-speech-voice-card')).not.toBeNull();
  });
});
