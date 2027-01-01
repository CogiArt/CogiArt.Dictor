// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { HttpHeaders, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { importProvidersFrom } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { kcTranslateLoader, KcNotifier, KcSessionEndService, provideCogiArtCommon } from '@cogiart/common/core';
import { TranslateLoader, TranslateModule, TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { DICTOR_APP_NAME, DICTOR_STORAGE_PREFIX } from '../../../domain/constants/cogiart-common.constants';
import { CORE_LANGUAGES } from '../../../domain/constants/ui-languages.constants';
import { BundledTranslateLoader } from '../../../testing/bundled-translate-loader.testing';
import { ToastService } from '../../toast/toast.service';
import { PasswordChangeComponent } from './password-change.component';

const CURRENT = 'old password 123';
const NEXT = 'a brand new password';

describe('PasswordChangeComponent', () => {
  let fixture: ComponentFixture<PasswordChangeComponent>;
  let http: HttpTestingController;
  const notifier: KcNotifier = { error: vi.fn() };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const query = (selector: string): HTMLElement | null => element().querySelector(selector);
  const text = (selector: string): string => query(selector)?.textContent?.replace(/\s+/g, ' ').trim() ?? '';
  const value = (selector: string): string => (query(selector) as HTMLInputElement).value;

  const type = async (selector: string, typed: string): Promise<void> => {
    const input = query(selector) as HTMLInputElement;
    input.value = typed;
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    await fixture.whenStable();
  };

  const fill = async (current: string, next: string, repeat: string): Promise<void> => {
    await type('#password-change-current', current);
    await type('#password-change-new', next);
    await type('#password-change-repeat', repeat);
  };

  const submit = async (): Promise<void> => {
    (query('#password-change-submit') as HTMLButtonElement).click();
    fixture.detectChanges();
    await fixture.whenStable();
  };

  const answer = async (status: number, headers?: HttpHeaders): Promise<void> => {
    const request = http.expectOne('/api/session/password');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ currentPassword: CURRENT, newPassword: NEXT });
    request.flush(null, { status, statusText: 'x', headers });
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [PasswordChangeComponent],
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
    await firstValueFrom(TestBed.inject(TranslateService).use('de'));
    fixture = TestBed.createComponent(PasswordChangeComponent);
    fixture.detectChanges();
  });

  afterEach(() => {
    http.verify();
    TestBed.resetTestingModule();
  });

  const leave = async (): Promise<void> => {
    TestBed.inject(KcSessionEndService).leave();
    fixture.detectChanges();
    await fixture.whenStable();
  };
  const typed = (): string[] => ['#password-change-current', '#password-change-new', '#password-change-repeat'].map(value);

  it('empties the typed passwords as soon as the person signs out', async () => {
    await fill(CURRENT, NEXT, NEXT);

    await leave();

    expect(typed()).toEqual(['', '', '']);
  });

  it('closes an open step-up on sign-out, so no change goes out with emptied fields', async () => {
    await fill(CURRENT, NEXT, NEXT);
    await submit();
    await answer(403, new HttpHeaders({ 'X-Kc-Fresh-Sign-In': 'required' }));
    expect(fixture.componentInstance.stepUp()).toBe(true);

    await leave();

    expect(fixture.componentInstance.stepUp()).toBe(false);
    expect(typed()).toEqual(['', '', '']);
    http.match(() => true);
  });

  it('offers the password manager the right fields and shows German texts', () => {
    expect(query('#password-change-current')?.getAttribute('autocomplete')).toBe('current-password');
    expect(query('#password-change-new')?.getAttribute('autocomplete')).toBe('new-password');
    expect(query('#password-change-repeat')?.getAttribute('autocomplete')).toBe('new-password');
    expect(text('h3')).toBe('Passwort ändern');
    expect(text('label[for="password-change-new"]')).toBe('Neues Passwort (mindestens 12 Zeichen)');
    expect(element().textContent).not.toMatch(/\bsettings\.security\.[a-z-]+/);
  });

  it('sends nothing for a short or a mismatched new password', async () => {
    await fill(CURRENT, 'short', 'short');
    await submit();
    expect(text('#password-change-error')).toContain('mindestens 12 Zeichen');

    await fill(CURRENT, NEXT, `${NEXT}x`);
    await submit();
    expect(text('#password-change-error')).toBe('Die beiden Passwörter stimmen nicht überein.');
    http.expectNone('/api/session/password');
  });

  it('changes the password, shows the success toast and empties the fields', async () => {
    const toast = TestBed.inject(ToastService);
    await fill(CURRENT, NEXT, NEXT);
    await submit();
    await answer(204);

    expect(toast.toasts().map((shown) => shown.textOrTpl)).toContain(
      'Das Passwort ist geändert. Alle anderen Sitzungen sind abgemeldet.',
    );
    expect(value('#password-change-current')).toBe('');
    expect(value('#password-change-new')).toBe('');
    expect(value('#password-change-repeat')).toBe('');
    expect(text('#password-change-error')).toBe('');
  });

  it('names a wrong current password and clears the fields', async () => {
    await fill(CURRENT, NEXT, NEXT);
    await submit();
    await answer(422);

    expect(text('#password-change-error')).toBe('Das aktuelle Passwort stimmt nicht.');
    expect(value('#password-change-current')).toBe('');
    expect(query('app-step-up-panel')).toBeNull();
  });

  it('opens the step-up panel and keeps the typed values when the API asks for a fresh sign-in', async () => {
    await fill(CURRENT, NEXT, NEXT);
    await submit();
    await answer(403, new HttpHeaders({ 'X-Kc-Fresh-Sign-In': 'required' }));
    http.expectOne('/api/session').flush({
      state: 'SignedIn',
      passwordMinLength: 12,
      passwordMaxLength: 128,
      setupCodeRequired: false,
      secondFactorRequired: false,
      serverMode: false,
    });
    fixture.detectChanges();

    expect(query('app-step-up-panel #kc-step-up-password')).not.toBeNull();
    expect(query('#kc-step-up-code')).toBeNull();
    expect(text('#password-change-error')).toContain('Bestätige zuerst noch einmal');
    expect(value('#password-change-current')).toBe(CURRENT);
    expect(value('#password-change-new')).toBe(NEXT);

    (query('app-step-up-panel .step-up-cancel') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(query('app-step-up-panel')).toBeNull();
  });

  it('empties the fields and closes the step-up panel when a later attempt succeeds (step-up done in another card)', async () => {
    await fill(CURRENT, NEXT, NEXT);
    await submit();
    await answer(403, new HttpHeaders({ 'X-Kc-Fresh-Sign-In': 'required' }));
    http.expectOne('/api/session').flush({
      state: 'SignedIn',
      passwordMinLength: 12,
      passwordMaxLength: 128,
      setupCodeRequired: false,
      secondFactorRequired: false,
      serverMode: false,
    });
    fixture.detectChanges();
    expect(query('app-step-up-panel')).not.toBeNull();

    await submit();
    await answer(204);

    expect(query('app-step-up-panel')).toBeNull();
    expect(value('#password-change-current')).toBe('');
    expect(value('#password-change-new')).toBe('');
    expect(value('#password-change-repeat')).toBe('');
  });

  it('shows the seconds of the brake', async () => {
    await fill(CURRENT, NEXT, NEXT);
    await submit();
    await answer(429, new HttpHeaders({ 'Retry-After': '90' }));

    expect(text('#password-change-error')).toContain('90');
  });
});
