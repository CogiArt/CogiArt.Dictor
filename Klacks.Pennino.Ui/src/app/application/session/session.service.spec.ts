// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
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

  it.each([
    [{ setupDone: false, signedIn: false }, 'SetupRequired'],
    [{ setupDone: true, signedIn: false }, 'SignedOut'],
    [{ setupDone: true, signedIn: true }, 'SignedIn'],
  ])('maps %o of GET /api/session to %s', (answer, expected) => {
    let result: string | null | undefined;
    session.refresh().subscribe((state) => (result = state));

    http.expectOne('/api/session').flush(answer);

    expect(result).toBe(expected);
    expect(session.state()).toBe(expected);
    expect(session.checkFailed()).toBe(false);
  });

  it('reports an unanswered state request as checkFailed and null, and clears it on the next answer', () => {
    const results: (string | null)[] = [];
    session.refresh().subscribe((state) => results.push(state));
    http.expectOne('/api/session').error(new ProgressEvent('error'), { status: 0, statusText: '' });

    expect(results).toEqual([null]);
    expect(session.checkFailed()).toBe(true);

    session.refresh().subscribe((state) => results.push(state));
    http.expectOne('/api/session').flush({ setupDone: true, signedIn: false });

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

  it('uses the password rules of the API', () => {
    expect(session.passwordMinLength()).toBe(12);
    expect(session.passwordMaxLength()).toBe(128);
  });
});
