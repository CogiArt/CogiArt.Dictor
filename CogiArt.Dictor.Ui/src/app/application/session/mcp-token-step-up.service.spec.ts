// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { McpTokenStepUpService } from './mcp-token-step-up.service';

const FRESH = new HttpHeaders({ 'X-Kc-Fresh-Sign-In': 'required' });

const refusal = (url: string, status: number, headers?: HttpHeaders): HttpErrorResponse =>
  new HttpErrorResponse({ url, status, headers });

describe('McpTokenStepUpService', () => {
  let service: McpTokenStepUpService;

  beforeEach(() => {
    service = TestBed.inject(McpTokenStepUpService);
  });

  afterEach(() => TestBed.resetTestingModule());

  it('takes the fresh-sign-in refusal of the token creation, also with an absolute address, and opens the panel', () => {
    expect(service.handles(refusal('http://127.0.0.1:5090/api/mcp/tokens', 403, FRESH))).toBe(true);
    expect(service.requested()).toBe(true);

    service.close();
    expect(service.requested()).toBe(false);
    expect(service.handles(refusal('/api/mcp/tokens', 403, FRESH))).toBe(true);
  });

  it('leaves every other error to the library', () => {
    expect(service.handles(refusal('/api/mcp/tokens', 403))).toBe(false);
    expect(service.handles(refusal('/api/mcp/tokens', 409))).toBe(false);
    expect(service.handles(refusal('/api/session/password', 403, FRESH))).toBe(false);
    expect(service.handles(refusal('/api/mcp/tokens/abc', 403, FRESH))).toBe(false);
    expect(service.handles(new Error('offline'))).toBe(false);
    expect(service.requested()).toBe(false);
  });
});
