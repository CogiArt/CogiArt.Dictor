// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { KC_OPENED_API_BASE } from '@cogiart/common/core';
import { DataFilingsService } from './data-filings.service';

describe('DataFilingsService', () => {
  it.each(['/api', '/dictor/api'])('gives the download address below %s', (base) => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), { provide: KC_OPENED_API_BASE, useValue: base }] });

    expect(TestBed.inject(DataFilingsService).downloadUrl('f1')).toBe(`${base}/filings/f1/download`);
  });
});
