// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ApiRoutes } from '../../domain/constants/api-routes.constants';
import { DataOrdersService } from './data-orders.service';

describe('DataOrdersService', () => {
  let service: DataOrdersService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(DataOrdersService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    TestBed.resetTestingModule();
  });

  it('sends an order without files as JSON', () => {
    service.createOrder({ text: 'Offerte', verbatim: false, templateKey: null }).subscribe();

    const request = http.expectOne(ApiRoutes.ORDERS);
    expect(request.request.body).toEqual({ text: 'Offerte', verbatim: false, templateKey: null });
    request.flush({});
  });

  it('sends an order with files as multipart form with every file in the field files', () => {
    const files = [new File(['a'], 'alt.pdf'), new File(['b'], 'preise.md')];

    service.createOrder({ text: 'Offerte wie diese', verbatim: false, templateKey: null }, files).subscribe();

    const body = http.expectOne(ApiRoutes.ORDERS).request.body as FormData;
    expect(body).toBeInstanceOf(FormData);
    expect(body.get('text')).toBe('Offerte wie diese');
    expect(body.get('verbatim')).toBe('false');
    expect(body.get('templateKey')).toBeNull();
    expect(body.getAll('files').map((entry) => (entry as File).name)).toEqual(['alt.pdf', 'preise.md']);
  });

  it('sends a revision with a file as multipart form', () => {
    service.revise('o1', { text: 'Hier die Liste' }, [new File(['x'], 'liste.txt')]).subscribe();

    const body = http.expectOne(`${ApiRoutes.ORDERS}/o1/messages`).request.body as FormData;
    expect(body.get('text')).toBe('Hier die Liste');
    expect((body.get('files') as File).name).toBe('liste.txt');
    expect(body.get('confirmInsertedValues')).toBeNull();
  });

  it('sends the consent for inserted values as JSON field and as form field', () => {
    service.revise('o1', { text: 'Kürzer', confirmInsertedValues: true }).subscribe();
    service.revise('o1', { text: 'Kürzer', confirmInsertedValues: true }, [new File(['x'], 'liste.txt')]).subscribe();

    const [json, form] = http.match(`${ApiRoutes.ORDERS}/o1/messages`);
    expect(json.request.body).toEqual({ text: 'Kürzer', confirmInsertedValues: true });
    expect((form.request.body as FormData).get('confirmInsertedValues')).toBe('true');
    json.flush({});
    form.flush({});
  });
});
