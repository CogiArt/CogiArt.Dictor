// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { ApplicationInitStatus } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { PreferenceSyncService } from '@klacks/common/appearance';
import de from '../assets/i18n/de.json';
import en from '../assets/i18n/en.json';
import { appConfig } from './app.config';
import { SessionService } from './application/session/session.service';
import { REQUEST_GUARD_HEADER_NAME, REQUEST_GUARD_HEADER_VALUE } from './domain/constants/request-header.constants';
import { ToastService } from './presentation/toast/toast.service';

const PREFERENCES = '/api/preferences';
const LANGUAGE_FILE = './assets/i18n/';

describe('appConfig with Klacks.Common', () => {
  let backend: HttpTestingController;

  const languageFile = async (language: string, texts: Record<string, string>): Promise<void> => {
    let request: TestRequest | undefined;
    await vi.waitFor(() => {
      request = backend.expectOne((candidate) => candidate.url.startsWith(`${LANGUAGE_FILE}${language}.json`));
    });
    request?.flush(texts);
  };

  const start = async (): Promise<void> => {
    TestBed.configureTestingModule({ providers: [...appConfig.providers, provideHttpClientTesting()] });
    const done = TestBed.inject(ApplicationInitStatus).donePromise;
    backend = TestBed.inject(HttpTestingController);
    await languageFile('de', de);
    await done;
  };

  const signIn = (): void => {
    TestBed.inject(SessionService).state.set('SignedIn');
    TestBed.tick();
  };

  beforeEach(() => {
    localStorage.clear();
    localStorage.setItem('pennino.language', 'de');
    localStorage.setItem('pennino.theme', 'dark');
  });

  afterEach(() => {
    backend.verify();
    localStorage.clear();
    document.documentElement.removeAttribute('data-theme');
  });

  it('starts with the browser copies under pennino. and asks the server only after the sign-in', async () => {
    await start();

    expect(document.documentElement.getAttribute('data-theme')).toBe('dark');
    expect(document.documentElement.lang).toBe('de');
    backend.expectNone(PREFERENCES);

    signIn();
    const load = backend.expectOne(PREFERENCES);
    expect(load.request.headers.get(REQUEST_GUARD_HEADER_NAME)).toBe(REQUEST_GUARD_HEADER_VALUE);
    load.flush({ theme: 'warm', language: 'en' });
    await languageFile('en', en);

    expect(document.documentElement.getAttribute('data-theme')).toBe('warm');
    expect(document.documentElement.lang).toBe('en');
    expect(localStorage.getItem('pennino.theme')).toBe('warm');
    expect(localStorage.getItem('pennino.language')).toBe('en');
  });

  it('writes a choice through Pennino\'s HttpClient, so the request guard header goes along', async () => {
    await start();

    TestBed.inject(PreferenceSyncService).changeTheme('blue');
    const write = backend.expectOne({ method: 'PUT', url: `${PREFERENCES}/theme` });

    expect(write.request.headers.get(REQUEST_GUARD_HEADER_NAME)).toBe(REQUEST_GUARD_HEADER_VALUE);
    expect(write.request.body).toEqual({ theme: 'blue' });
    write.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('shows a failed write as an error toast in the UI language, with Pennino as the app name', async () => {
    await start();

    TestBed.inject(PreferenceSyncService).changeTheme('light');
    backend.expectOne(`${PREFERENCES}/theme`).flush(null, { status: 500, statusText: 'Server Error' });

    const texts = TestBed.inject(ToastService).toasts().map((toast) => toast.textOrTpl);
    expect(texts).toHaveLength(1);
    expect(texts[0]).toContain('Pennino');
    expect(texts[0]).not.toContain('profile.settings');
  });
});
