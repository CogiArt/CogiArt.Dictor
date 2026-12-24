// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { ApplicationInitStatus } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { PreferenceSyncService } from '@cogiart/common/appearance';
import { KcLinkedSignInService, KcShellSignOutService, SessionStateService } from '@cogiart/common/auth';
import { KC_PAGE_LOADER, KcPageLoader } from '@cogiart/common/reload';
import de from '../assets/i18n/de.json';
import en from '../assets/i18n/en.json';
import { appConfig } from './app.config';
import { SessionService } from './application/session/session.service';
import { REQUEST_GUARD_HEADER_NAME, REQUEST_GUARD_HEADER_VALUE } from './domain/constants/request-header.constants';
import { ToastService } from './presentation/toast/toast.service';

const PREFERENCES = '/api/preferences';
const LANGUAGE_FILE = './assets/i18n/';

describe('appConfig with CogiArt.Common', () => {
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

  const answerLink = (): void => {
    const asked = backend.match((request) => request.url.startsWith('/api/app-link/'));
    expect(asked.length).toBeGreaterThan(0);
    for (const request of asked) {
      expect(request.request.headers.get('X-Kc-Background')).toBe('1');
      request.flush({ state: 'None', sourceName: null, pictureVersion: null });
    }
  };

  beforeEach(() => {
    localStorage.clear();
    localStorage.setItem('dictor.language', 'de');
    localStorage.setItem('dictor.theme', 'dark');
  });

  afterEach(() => {
    backend.verify();
    localStorage.clear();
    document.documentElement.removeAttribute('data-theme');
  });

  it('starts with the browser copies under dictor. and asks the server only after the sign-in', async () => {
    await start();

    expect(document.documentElement.getAttribute('data-theme')).toBe('dark');
    expect(document.documentElement.lang).toBe('de');
    backend.expectNone(PREFERENCES);

    signIn();
    const load = backend.expectOne(PREFERENCES);
    expect(load.request.headers.get(REQUEST_GUARD_HEADER_NAME)).toBe(REQUEST_GUARD_HEADER_VALUE);
    expect(load.request.headers.get('X-Kc-Background')).toBe('1');
    load.flush({ theme: 'warm', language: 'en' });
    answerLink();
    await languageFile('en', en);

    expect(document.documentElement.getAttribute('data-theme')).toBe('warm');
    expect(document.documentElement.lang).toBe('en');
    expect(localStorage.getItem('dictor.theme')).toBe('warm');
    expect(localStorage.getItem('dictor.language')).toBe('en');
  });

  it('gives the library the session state Dictor already has, without asking again', async () => {
    await start();
    const session = TestBed.inject(SessionService);
    const library = TestBed.inject(SessionStateService);
    expect(library.state()).toBeNull();

    session.refresh().subscribe();
    backend.expectOne('/api/session').flush({
      state: 'SignedIn', passwordMinLength: 12, passwordMaxLength: 128, setupCodeRequired: false, secondFactorRequired: true,
      serverMode: false, signedInVia: 'Source',
    });

    expect(library.state()).toMatchObject({ state: 'SignedIn', signedInVia: 'Source', secondFactorRequired: true });
    backend.expectNone('/api/session');

    session.markSignedOut();
    expect(library.state()?.state).toBe('SignedOut');

    library.load().subscribe();
    backend.expectOne('/api/session').flush({
      state: 'SignedIn', passwordMinLength: 12, passwordMaxLength: 128, setupCodeRequired: false, secondFactorRequired: false,
      serverMode: false, signedInVia: 'Password',
    });
    expect(session.state()).toBe('SignedIn');
    expect(library.state()).toMatchObject({ signedInVia: 'Password', secondFactorRequired: false });
  });

  it('hands the library the server facts of the session answer instead of assuming a local install', async () => {
    await start();
    const library = TestBed.inject(SessionStateService);

    TestBed.inject(SessionService).refresh().subscribe();
    backend.expectOne('/api/session').flush({
      state: 'SetupRequired', passwordMinLength: 12, passwordMaxLength: 128, setupCodeRequired: true, secondFactorRequired: false,
      passkeysEnabled: true, serverMode: true, signInAtHouse: true,
    });

    expect(library.state()).toMatchObject({ serverMode: true, setupCodeRequired: true, passkeysEnabled: true, signInAtHouse: true });
  });

  it('can build the sign-out and the shared sign-in of the library from its own providers', async () => {
    await start();

    expect(TestBed.inject(KcShellSignOutService)).toBeTruthy();
    expect(TestBed.inject(KcLinkedSignInService).takesPart()).toBe(false);
  });

  it('writes a choice through Dictor\'s HttpClient, so the request guard header goes along', async () => {
    await start();

    TestBed.inject(PreferenceSyncService).changeTheme('blue');
    const write = backend.expectOne({ method: 'PUT', url: `${PREFERENCES}/theme` });

    expect(write.request.headers.get(REQUEST_GUARD_HEADER_NAME)).toBe(REQUEST_GUARD_HEADER_VALUE);
    expect(write.request.body).toEqual({ theme: 'blue' });
    write.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('shows a failed write as an error toast in the UI language, with Dictor as the app name', async () => {
    await start();

    TestBed.inject(PreferenceSyncService).changeTheme('light');
    backend.expectOne(`${PREFERENCES}/theme`).flush(null, { status: 500, statusText: 'Server Error' });

    const texts = TestBed.inject(ToastService).toasts().map((toast) => toast.textOrTpl);
    expect(texts).toHaveLength(1);
    expect(texts[0]).toContain('Dictor');
    expect(texts[0]).not.toContain('profile.settings');
  });

  it('loads the target page in full when a part of the app cannot be loaded after an update', async () => {
    const loader: KcPageLoader = {
      origin: 'http://localhost:3000',
      baseUri: 'http://localhost:3000/',
      assign: vi.fn(),
      reachable: () => Promise.resolve(true),
    };
    TestBed.overrideProvider(KC_PAGE_LOADER, { useValue: loader });
    sessionStorage.clear();
    await start();
    const router = TestBed.inject(Router);
    router.resetConfig([
      { path: 'gone', loadComponent: () => Promise.reject(new TypeError('Failed to fetch dynamically imported module: /chunk-x.js')) },
    ]);

    await expect(router.navigateByUrl('/gone')).rejects.toThrow();

    await vi.waitFor(() => expect(loader.assign).toHaveBeenCalledWith('http://localhost:3000/gone'));
  });
});
