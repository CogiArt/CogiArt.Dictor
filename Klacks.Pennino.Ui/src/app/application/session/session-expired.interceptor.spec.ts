// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { SessionState } from '../../domain/models/session/session-state.type';
import { penninoRequestInterceptor } from '../../infrastructure/http/pennino-request.interceptor';
import { sessionExpiredInterceptor } from './session-expired.interceptor';
import { SessionService } from './session.service';

describe('sessionExpiredInterceptor and the request-guard header', () => {
  let client: HttpClient;
  let http: HttpTestingController;
  let navigate: ReturnType<typeof vi.spyOn>;
  const state = signal<SessionState | null>('SignedIn');
  const markSignedOut = vi.fn(() => state.set('SignedOut'));

  beforeEach(() => {
    state.set('SignedIn');
    markSignedOut.mockClear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([penninoRequestInterceptor, sessionExpiredInterceptor])),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: SessionService, useValue: { markSignedOut, state } },
      ],
    });
    client = TestBed.inject(HttpClient);
    http = TestBed.inject(HttpTestingController);
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'url', 'get').mockReturnValue('/drafts');
    navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
  });

  afterEach(() => {
    http.verify();
    vi.restoreAllMocks();
    TestBed.resetTestingModule();
  });

  const fail = (method: 'GET' | 'POST', url: string, status: number): void => {
    const call = method === 'GET' ? client.get(url) : client.post(url, {});
    call.subscribe({ error: () => undefined });
    http.expectOne({ method, url }).flush(null, { status, statusText: 'x' });
  };

  it('adds X-Pennino-Request: 1 to calls below /api only', () => {
    client.get('/api/orders').subscribe();
    client.get('/assets/i18n/de.json').subscribe();

    expect(http.expectOne('/api/orders').request.headers.get('X-Pennino-Request')).toBe('1');
    expect(http.expectOne('/assets/i18n/de.json').request.headers.has('X-Pennino-Request')).toBe(false);
  });

  it('ends the session and opens the sign-in page with the current page on a 401 of a guarded call', () => {
    fail('GET', '/api/orders', 401);

    expect(markSignedOut).toHaveBeenCalledTimes(1);
    expect(navigate).toHaveBeenCalledWith(['/login'], { queryParams: { returnUrl: '/drafts' } });
  });

  it('leaves a 401 of the sign-in alone (wrong password) and every other status too', () => {
    fail('POST', '/api/session/login', 401);
    fail('GET', '/api/orders', 409);

    expect(markSignedOut).not.toHaveBeenCalled();
    expect(navigate).not.toHaveBeenCalled();
  });

  it('navigates once when several guarded calls answer 401', () => {
    fail('GET', '/api/orders', 401);
    fail('GET', '/api/filings', 401);

    expect(navigate).toHaveBeenCalledTimes(1);
  });
});
