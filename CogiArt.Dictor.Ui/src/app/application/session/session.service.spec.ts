// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { KC_SIGN_OUT_WAIT_MS } from '@cogiart/common/auth';
import { kcSessionKind, KcSessionRestrictionService } from '@cogiart/common/core';
import { LibrarySessionStateService } from './library-session-state.service';
import { SessionService } from './session.service';

describe('SessionService', () => {
  let session: SessionService;
  let http: HttpTestingController;
  const noContent = { status: 204, statusText: 'No Content' };

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    session = TestBed.inject(SessionService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    TestBed.resetTestingModule();
  });

  const answer = (state: string, secondFactorRequired = false) => ({
    state,
    passwordMinLength: 12,
    passwordMaxLength: 128,
    setupCodeRequired: false,
    secondFactorRequired,
    passkeysEnabled: false,
    serverMode: false,
  });

  it.each(['SetupRequired', 'SignedOut', 'SignedIn'])('takes the state %s of GET /api/session', (expected) => {
    let result: string | null | undefined;
    session.refresh().subscribe((state) => (result = state));

    http.expectOne('/api/session').flush(answer(expected));

    expect(result).toBe(expected);
    expect(session.state()).toBe(expected);
    expect(session.checkFailed()).toBe(false);
  });

  it('keeps the kind of an emergency-link session apart from the own password, also for the library', () => {
    session.refresh().subscribe();
    http.expectOne('/api/session').flush({ ...answer('SignedIn'), signedInVia: 'EmergencyLink', signInAtHouse: true });

    expect(session.throughEmergencyLink()).toBe(true);
    expect(session.throughSource()).toBe(false);
    expect(kcSessionKind()).toBe('EmergencyLink');
    expect(TestBed.runInInjectionContext(() => new LibrarySessionStateService()).state()?.signedInVia).toBe('EmergencyLink');
  });

  it('hands on that the session is restricted, to the notice of the frame and to the library, until the sign-out', () => {
    const restriction = TestBed.inject(KcSessionRestrictionService);
    const library = TestBed.runInInjectionContext(() => new LibrarySessionStateService());
    session.refresh().subscribe();
    http.expectOne('/api/session').flush({ ...answer('SignedIn'), recoveryRestricted: true });

    expect(restriction.restricted()).toBe(true);
    expect(library.state()?.recoveryRestricted).toBe(true);

    session.markSignedOut();
    expect(restriction.restricted()).toBe(false);
    expect(library.state()?.recoveryRestricted).toBe(false);
  });

  describe('the end of the session another window told of, for the library', () => {
    let library: LibrarySessionStateService;
    let answers: (string | undefined)[];

    beforeEach(() => {
      vi.useFakeTimers();
      session.refresh().subscribe();
      http.expectOne('/api/session').flush(answer('SignedIn'));
      library = TestBed.runInInjectionContext(() => new LibrarySessionStateService());
      answers = [];
      library.endedElsewhere().subscribe((state) => answers.push(state?.state));
    });
    afterEach(() => vi.useRealTimers());

    it.each(['SignedIn', 'SignedOut'])('leaves the decision to the server, which says %s', (expected) => {
      expect(session.state()).toBe('SignedIn');
      http.expectOne('/api/session').flush(answer(expected));

      expect([session.state(), answers]).toEqual([expected, [expected]]);
    });

    it('counts when the state cannot be read', () => {
      http.expectOne('/api/session').flush(null, { status: 503, statusText: 'Error' });

      expect([session.state(), answers]).toEqual(['SignedOut', ['SignedOut']]);
    });

    it('counts when the server does not answer in time', () => {
      const request = http.expectOne('/api/session');
      vi.advanceTimersByTime(KC_SIGN_OUT_WAIT_MS);

      expect(request.cancelled).toBe(true);
      expect([session.state(), answers]).toEqual(['SignedOut', ['SignedOut']]);
    });
  });

  it('counts a session as unrestricted when the API does not say otherwise', () => {
    session.refresh().subscribe();
    http.expectOne('/api/session').flush({ ...answer('SignedIn'), recoveryRestricted: true });
    session.refresh().subscribe();
    http.expectOne('/api/session').flush(answer('SignedIn'));

    expect(TestBed.inject(KcSessionRestrictionService).restricted()).toBe(false);
  });

  it('reports an unanswered state request as checkFailed and null, and clears it on the next answer', () => {
    const results: (string | null)[] = [];
    session.refresh().subscribe((state) => results.push(state));
    http.expectOne('/api/session').error(new ProgressEvent('error'), { status: 0, statusText: '' });

    expect(results).toEqual([null]);
    expect(session.checkFailed()).toBe(true);

    session.refresh().subscribe((state) => results.push(state));
    http.expectOne('/api/session').flush(answer('SignedOut'));

    expect(results).toEqual([null, 'SignedOut']);
    expect(session.checkFailed()).toBe(false);
  });

  it('sends only the password with setup and sign-in and marks the session signed in on success', () => {
    session.setup('a long first password').subscribe();
    const setup = http.expectOne('/api/session/setup');
    expect(setup.request.method).toBe('POST');
    expect(setup.request.body).toEqual({ password: 'a long first password' });
    setup.flush(null, noContent);
    expect(session.state()).toBe('SignedIn');

    session.markSignedOut();
    session.login('a long first password').subscribe();
    const login = http.expectOne('/api/session/login');
    expect(login.request.body).toEqual({ password: 'a long first password' });
    login.flush(null, noContent);
    expect(session.state()).toBe('SignedIn');
  });

  it('keeps the state after a wrong password', () => {
    session.markSignedOut();
    const errors: unknown[] = [];
    session.login('wrong password!').subscribe({ error: (error: unknown) => errors.push(error) });
    http.expectOne('/api/session/login').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(errors).toHaveLength(1);
    expect(session.state()).toBe('SignedOut');
  });

  it('marks the session signed out only after the API confirmed the sign-out', () => {
    session.login('a long first password').subscribe();
    http.expectOne('/api/session/login').flush(null, noContent);

    session.logout().subscribe({ error: () => undefined });
    http.expectOne('/api/session/logout').flush(null, { status: 500, statusText: 'Error' });
    expect(session.state()).toBe('SignedIn');

    session.logout().subscribe();
    http.expectOne('/api/session/logout').flush(null, noContent);
    expect(session.state()).toBe('SignedOut');
  });

  it('takes the password rules and whether a code is needed from the API', () => {
    session.refresh().subscribe();
    http.expectOne('/api/session').flush({ ...answer('SignedOut', true), passwordMinLength: 14, passwordMaxLength: 100 });

    expect(session.passwordMinLength()).toBe(14);
    expect(session.passwordMaxLength()).toBe(100);
    expect(session.secondFactorRequired()).toBe(true);
  });

  it('sends the authenticator code or a recovery code with the password', () => {
    session.login('a long first password', '123 456').subscribe();
    http.expectOne('/api/session/login').flush(null, noContent);
    session.login('a long first password', 'abcde-fghij').subscribe();
    const recovery = http.expectOne('/api/session/login');

    expect(recovery.request.body).toEqual({ password: 'a long first password', recoveryCode: 'abcde-fghij' });
    recovery.flush(null, noContent);
  });

  it('uses the password rules of the API', () => {
    expect(session.passwordMinLength()).toBe(12);
    expect(session.passwordMaxLength()).toBe(128);
  });
});
