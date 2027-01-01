// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { importProvidersFrom } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, RouterStateSnapshot } from '@angular/router';
import { kcTranslateLoader, KcNotifier, KcUnsavedInputService, provideCogiArtCommon } from '@cogiart/common/core';
import { kcUnsavedInputGuard } from '@cogiart/common/frame';
import { LanguageService } from '@cogiart/common/language';
import { TranslateLoader, TranslateModule, TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { ApiRoutes } from '../../../domain/constants/api-routes.constants';
import { DICTOR_APP_NAME, DICTOR_STORAGE_PREFIX } from '../../../domain/constants/cogiart-common.constants';
import { CORE_LANGUAGES } from '../../../domain/constants/ui-languages.constants';
import { ProfileDetails } from '../../../domain/models/settings/profile-details.interface';
import { BundledTranslateLoader } from '../../../testing/bundled-translate-loader.testing';
import { ProfileSettingsComponent } from './profile-settings.component';

const PROFILE: ProfileDetails = {
  sender: 'Hans Muster',
  place: 'Bern',
  country: 'CH',
  signature: 'Hans',
  language: 'de',
  languages: ['de', 'en', 'fr', 'it'],
  countries: ['CH', 'DE', 'FR', 'IT'],
};

describe('ProfileSettingsComponent', () => {
  let fixture: ComponentFixture<ProfileSettingsComponent>;
  let http: HttpTestingController;
  const notifier: KcNotifier = { error: vi.fn() };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const options = (selector: string): string[][] =>
    [...element().querySelectorAll<HTMLOptionElement>(`${selector} option`)].map((option) => [option.value, option.textContent?.trim() ?? '']);

  const render = async (language: 'de' | 'en'): Promise<void> => {
    TestBed.inject(LanguageService).language.set(language);
    await firstValueFrom(TestBed.inject(TranslateService).use(language));
    fixture = TestBed.createComponent(ProfileSettingsComponent);
    fixture.detectChanges();
    http.expectOne(ApiRoutes.SETTINGS_PROFILE).flush(PROFILE);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      imports: [ProfileSettingsComponent],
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
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('names the document languages and countries in German, sorted by name', async () => {
    await render('de');

    expect(options('#profile-language')).toEqual([
      ['de', 'Deutsch'],
      ['en', 'Englisch'],
      ['fr', 'Französisch'],
      ['it', 'Italienisch'],
    ]);
    expect(options('#profile-country')).toEqual([
      ['DE', 'Deutschland'],
      ['FR', 'Frankreich'],
      ['IT', 'Italien'],
      ['CH', 'Schweiz'],
    ]);
  });

  it('names them in English when the UI is English', async () => {
    await render('en');

    expect(options('#profile-language').map(([, name]) => name)).toEqual(['English', 'French', 'German', 'Italian']);
    expect(options('#profile-country').map(([, name]) => name)).toEqual(['France', 'Germany', 'Italy', 'Switzerland']);
  });

  it('says at the signature where the name comes from while it is empty', async () => {
    await render('de');

    const hint = element().querySelector('#profile-signature-hint')?.textContent;
    expect(hint).toContain('Ist sie leer, nimmt Dictor Vorname und Nachname aus «Über mich»');
    expect(element().querySelector('#profile-signature')?.getAttribute('aria-describedby')).toBe('profile-signature-hint');
  });

  it('saves the chosen country and language', async () => {
    await render('de');

    fixture.componentInstance.country.set('FR');
    fixture.componentInstance.language.set('fr');
    fixture.componentInstance.save(new Event('submit'));
    const request = http.expectOne(ApiRoutes.SETTINGS_PROFILE);
    request.flush({ ...PROFILE, country: 'FR', language: 'fr' });

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ sender: 'Hans Muster', place: 'Bern', country: 'FR', signature: 'Hans', language: 'fr' });
    expect(fixture.componentInstance.country()).toBe('FR');
  });

  it('counts as unsaved from the first change until it is saved', async () => {
    await render('de');
    const unsaved = TestBed.inject(KcUnsavedInputService);
    expect(unsaved.hasUnsavedInput()).toBe(false);

    fixture.componentInstance.sender.set('Muster Gartenbau');
    expect(unsaved.hasUnsavedInput()).toBe(true);
    fixture.componentInstance.save(new Event('submit'));
    http.expectOne(ApiRoutes.SETTINGS_PROFILE).flush({ ...PROFILE, sender: 'Muster Gartenbau' });

    expect(unsaved.hasUnsavedInput()).toBe(false);
  });

  it('asks in a dialog before the page with unsaved sender details is left', async () => {
    await render('de');
    fixture.componentInstance.sender.set('Muster Gartenbau');

    const answer = TestBed.runInInjectionContext(() =>
      kcUnsavedInputGuard({}, {} as ActivatedRouteSnapshot, {} as RouterStateSnapshot, {} as RouterStateSnapshot),
    ) as Promise<boolean>;
    await fixture.whenStable();

    expect(document.body.querySelector('.modal')?.textContent).toContain('Änderungen verwerfen?');
    document.body.querySelector<HTMLElement>('.modal .btn-close, .modal .cancel-btn, .modal button')!.click();
    expect(await answer).toBe(false);
  });
});

