// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { importProvidersFrom } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { kcTranslateLoader, KcNotifier, provideCogiArtCommon } from '@cogiart/common/core';
import { provideRouter } from '@angular/router';
import { THEME_OPTIONS } from '@cogiart/common/theme';
import { ActivatedRoute } from '@angular/router';
import { TranslateLoader, TranslateModule, TranslateService } from '@ngx-translate/core';
import { BehaviorSubject, firstValueFrom } from 'rxjs';
import { DICTOR_APP_NAME, DICTOR_STORAGE_PREFIX } from '../../../domain/constants/cogiart-common.constants';
import { CORE_LANGUAGES } from '../../../domain/constants/ui-languages.constants';
import { BundledTranslateLoader } from '../../../testing/bundled-translate-loader.testing';
import { ProfileComponent } from './profile.component';

const RAW_KEY = /\b(?:profile|theme|settings)\.[a-z-]+(?:\.[a-z-]+)?\b/;

describe('ProfileComponent', () => {
  let fixture: ComponentFixture<ProfileComponent>;
  const notifier: KcNotifier = { error: vi.fn() };
  let fragment: BehaviorSubject<string | null>;

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const text = (selector: string): string => element().querySelector(selector)?.textContent?.trim() ?? '';

  const render = async (language: string): Promise<void> => {
    await firstValueFrom(TestBed.inject(TranslateService).use(language));
    fixture = TestBed.createComponent(ProfileComponent);
    fixture.detectChanges();
  };

  beforeEach(() => {
    localStorage.clear();
    fragment = new BehaviorSubject<string | null>(null);
    TestBed.configureTestingModule({
      imports: [ProfileComponent],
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

  it('shows the appearance card of CogiArt.Common in its tile with Dictor\'s language hint', async () => {
    await render('de');

    expect(element().querySelector('kc-appearance-card#settings-appearance-card')).not.toBeNull();
    expect(text('#kc-appearance-header')).toBe('Persönliche Einstellungen');
    expect(text('#kc-appearance-language-hint')).toContain('Dictor');
    expect(element().querySelector('#settings-language')).toBeNull();
    expect(element().querySelector('#settings-theme')).toBeNull();
  });

  it('shows theme and language for all apps and the sender and sign-in under Dictor', async () => {
    await render('de');

    expect(text('#kc-section-all h2')).toBe('Allgemein');
    expect(element().querySelector('#kc-section-all kc-appearance-card')).not.toBeNull();
    expect(text('#kc-section-write h2')).toBe('Dictor');
    expect(element().querySelector('#kc-section-write app-profile-settings')).not.toBeNull();
    expect(element().querySelector('#kc-section-write app-security-settings')).not.toBeNull();
  });

  it('leads to the help from a card under Dictor, after sign-in and security', async () => {
    await render('de');

    expect(element().querySelector('#kc-section-write #profile-help-card a')?.getAttribute('href')).toBe('/help');
    expect(text('#profile-help-card a')).toBe('Hilfe öffnen');
  });

  it('puts the sender details and the help into the shared card grid, inside the wrapper of Dictor\'s own section', async () => {
    await render('de');

    const grid = element().querySelector('#kc-section-write .kc-sections-own .card-grid');
    expect([...(grid?.children ?? [])].map((card) => card.id)).toEqual(['profile-sender-card', 'profile-help-card']);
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

  it.each([
    ['de', 'Anmeldung und Sicherheit', 'Passwort ändern'],
    ['en', 'Sign-in and security', 'Change password'],
  ])('shows the section sign-in and security after the appearance and the sender details in %s', async (language, heading, password) => {
    await render(language);

    expect(text('#settings-security-heading')).toBe(heading);
    const tiles = [...element().querySelectorAll('#settings-security-row > *')].map((tile) => tile.id);
    expect(tiles).toEqual(['settings-password-card', 'settings-totp-card', 'settings-sign-in-log-card']);
    expect(text('#settings-password-card h3')).toBe(password);
    expect(element().querySelector('#settings-totp-card #kc-totp-title')).not.toBeNull();
    expect(element().querySelector('#settings-sign-in-log-card')).not.toBeNull();
    const order = [...element().querySelectorAll('kc-appearance-card, app-profile-settings, app-security-settings')].map((node) =>
      node.tagName.toLowerCase(),
    );
    expect(order).toEqual(['kc-appearance-card', 'app-profile-settings', 'app-security-settings']);
    expect(text('#settings-security')).not.toMatch(/\b(?:settings\.security|auth)\.[a-z-]+/);
  });
});
