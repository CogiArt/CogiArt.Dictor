// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ApiRoutes } from '../../domain/constants/api-routes.constants';
import { DataMcpService } from './data-mcp.service';

describe('DataMcpService', () => {
  let service: DataMcpService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(DataMcpService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    TestBed.resetTestingModule();
  });

  it('lists the keys with a GET on api/mcp/tokens', () => {
    service.list().subscribe();

    const request = http.expectOne(ApiRoutes.MCP_KEYS);
    expect(request.request.method).toBe('GET');
    request.flush([]);
  });

  it('creates a key with label and visibility only', () => {
    service.create({ label: 'Claude Code', visibility: 'OwnOrders' }).subscribe();

    const request = http.expectOne(ApiRoutes.MCP_KEYS);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ label: 'Claude Code', visibility: 'OwnOrders' });
    request.flush({});
  });

  it('revokes a key with a DELETE on its id', () => {
    service.revoke('k 1').subscribe();

    const request = http.expectOne(`${ApiRoutes.MCP_KEYS}/k%201`);
    expect(request.request.method).toBe('DELETE');
    request.flush(null);
  });
});
