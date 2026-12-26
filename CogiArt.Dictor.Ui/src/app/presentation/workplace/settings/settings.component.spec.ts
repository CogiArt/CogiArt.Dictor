// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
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
