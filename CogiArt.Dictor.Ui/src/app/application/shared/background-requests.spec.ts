// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { kcBackgroundInterceptor } from '@cogiart/common/core';
import { dictorRequestInterceptor } from '../../infrastructure/http/dictor-request.interceptor';
import { backgroundRequestsInterceptor } from './background-requests.interceptor';
import { BackgroundRequestsService } from './background-requests.service';

const HEADER = 'X-Kc-Background';

describe('background requests', () => {
  let http: HttpClient;
  let testing: HttpTestingController;
  let background: BackgroundRequestsService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([dictorRequestInterceptor, backgroundRequestsInterceptor, kcBackgroundInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    testing = TestBed.inject(HttpTestingController);
    background = TestBed.inject(BackgroundRequestsService);
  });

  const headerOf = (url: string): string | null => testing.expectOne(url).request.headers.get(HEADER);

  it('marks what is asked inside run and nothing else', () => {
    background.run(() => http.get('/api/orders').subscribe());
    expect(headerOf('/api/orders')).toBe('1');

    http.get('/api/filings').subscribe();
    expect(headerOf('/api/filings')).toBeNull();
  });

  it('forgets the mark when the work throws', () => {
    expect(() => background.run(() => { throw new Error('boom'); })).toThrow();

    expect(background.active).toBe(false);
  });

  it('keeps the request guard header on the sign-in start of the library', () => {
    http.post('/api/app-link/sign-in/start', null).subscribe();

    expect(testing.expectOne('/api/app-link/sign-in/start').request.headers.get('X-Dictor-Request')).toBe('1');
  });
});
