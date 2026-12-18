// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { importProvidersFrom } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { kcTranslateLoader, KcNotifier, provideKlacksCommon } from '@klacks/common/core';
import { THEME_OPTIONS } from '@klacks/common/theme';
import { ActivatedRoute } from '@angular/router';
import { TranslateLoader, TranslateModule, TranslateService } from '@ngx-translate/core';
import { BehaviorSubject, firstValueFrom } from 'rxjs';
import { PENNINO_APP_NAME, PENNINO_STORAGE_PREFIX } from '../../../domain/constants/klacks-common.constants';
import { CORE_LANGUAGES } from '../../../domain/constants/ui-languages.constants';
import { BundledTranslateLoader } from '../../../testing/bundled-translate-loader.testing';
import { SettingsComponent } from './settings.component';

const RAW_KEY = /\b(?:profile|theme|settings)\.[a-z-]+(?:\.[a-z-]+)?\b/;

describe('SettingsComponent appearance', () => {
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
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: ActivatedRoute, useValue: { fragment } },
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
      ],
    });
  });

  it('shows the appearance card of Klacks.Common in its tile with Pennino\'s language hint', async () => {
    await render('de');

    expect(element().querySelector('.settings-tile kc-appearance-card#settings-appearance-card')).not.toBeNull();
    expect(text('#kc-appearance-header')).toBe('Persönliche Einstellungen');
    expect(text('#kc-appearance-language-hint')).toContain('Pennino');
    expect(element().querySelector('#settings-language')).toBeNull();
    expect(element().querySelector('#settings-theme')).toBeNull();
  });

  it('shows the AI section of Klacks.Common under its heading, between the details and the external AI tools', async () => {
    await render('de');

    expect(text('#settings-ai-heading')).toBe('KI-Modelle');
    expect(element().querySelector('section.settings-ai kc-llm-settings-section#settings-ai')).not.toBeNull();
    expect(element().querySelector('#settings-model-title')).toBeNull();
    const order = [...element().querySelectorAll('app-profile-settings, kc-llm-settings-section, app-mcp-settings')].map((node) =>
      node.tagName.toLowerCase(),
    );
    expect(order).toEqual(['app-profile-settings', 'kc-llm-settings-section', 'app-mcp-settings']);
  });

  it('offers the eight themes and only German and English', async () => {
    await render('en');

    expect(element().querySelectorAll('#kc-appearance-theme-select option')).toHaveLength(THEME_OPTIONS.length);
    const languages = [...element().querySelectorAll<HTMLOptionElement>('#kc-appearance-language-select option')].map(
      (option) => option.value,
    );
    expect(languages).toEqual([...CORE_LANGUAGES]);
  });

  it.each([['de'], ['en']])('shows no raw key of the card in %s', async (language) => {
    await render(language);

    expect(text('#settings-appearance-card')).not.toMatch(RAW_KEY);
  });

  it('shows the speech tiles of Klacks.Common (with the voice) and Pennino\'s dictation tile in the section Sprache', async () => {
    await render('de');

    expect(text('#settings-speech-heading')).toBe('Sprache');
    const tiles = [...element().querySelectorAll('#settings-speech-row > .settings-tile')].map((tile) => tile.id);
    expect(tiles).toEqual([
      'settings-speech-card',
      'settings-dictation-card',
      'settings-glossary-card',
      'settings-microphone-card',
      'settings-voice-card',
    ]);
    expect(text('#dictation-settings-title')).toBe('Diktieren in Pennino');
    expect(element().querySelector('#dictation-windows-privacy')).toBeNull();
  });

  it.each([['de'], ['en']])('shows no raw key in the speech section in %s', async (language) => {
    await render(language);

    expect(text('#settings-dictation-card')).not.toMatch(RAW_KEY);
    expect(text('#settings-glossary-card')).not.toMatch(/\bsettings\.speech\./);
    expect(text('#settings-microphone-card')).not.toMatch(/\bsettings\.speech\./);
    expect(text('#settings-voice-card')).not.toMatch(/\b(?:settings\.speech|speech\.voice-error)\./);
  });
  it.each([
    ['de', 'Anmeldung und Sicherheit', 'Passwort ändern'],
    ['en', 'Sign-in and security', 'Change password'],
  ])('shows the section sign-in and security after the external AI tools in %s', async (language, heading, password) => {
    await render(language);

    expect(text('#settings-security-heading')).toBe(heading);
    const tiles = [...element().querySelectorAll('#settings-security-row > .settings-tile')].map((tile) => tile.id);
    expect(tiles).toEqual(['settings-password-card', 'settings-totp-card', 'settings-sign-in-log-card']);
    expect(text('#password-change-title')).toBe(password);
    expect(element().querySelector('#settings-totp-card #kc-totp-title')).not.toBeNull();
    expect(element().querySelector('#settings-sign-in-log-card')).not.toBeNull();
    const order = [...element().querySelectorAll('app-mcp-settings, app-security-settings, kc-appearance-card')].map((node) =>
      node.tagName.toLowerCase(),
    );
    expect(order).toEqual(['app-mcp-settings', 'app-security-settings', 'kc-appearance-card']);
    expect(text('#settings-security')).not.toMatch(/\b(?:settings\.security|auth)\.[a-z-]+/);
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
});
