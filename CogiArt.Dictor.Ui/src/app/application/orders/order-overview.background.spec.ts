// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { kcBackgroundInterceptor } from '@cogiart/common/core';
import { backgroundRequestsInterceptor } from '../shared/background-requests.interceptor';
import { BackgroundRequestsService } from '../shared/background-requests.service';
import { OrderOverviewStore } from './order-overview.store';

describe('the lists loaded without the owner', () => {
  it('carry the background header through the real services', () => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([backgroundRequestsInterceptor, kcBackgroundInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    const http = TestBed.inject(HttpTestingController);
    const store = TestBed.inject(OrderOverviewStore);

    TestBed.inject(BackgroundRequestsService).run(() => store.refresh());

    expect(http.expectOne('/api/orders').request.headers.get('X-Kc-Background')).toBe('1');
    expect(http.expectOne('/api/filings').request.headers.get('X-Kc-Background')).toBe('1');
  });
});
