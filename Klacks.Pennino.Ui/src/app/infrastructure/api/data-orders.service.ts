// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * HTTP calls of the writing orders and the letter templates: list, detail, create (answers the first draft) and revise (answers
 * the draft of the new round). Create and revise wait for compose, render and preview on the server, with a model up to 120 s.
 */
import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiRoutes, ORDER_MESSAGES_SEGMENT } from '../../domain/constants/api-routes.constants';
import { Draft } from '../../domain/models/orders/draft.interface';
import { LetterTemplate } from '../../domain/models/orders/letter-template.interface';
import { OrderDetail } from '../../domain/models/orders/order-detail.interface';
import { OrderRequest } from '../../domain/models/orders/order-request.interface';
import { OrderSummary } from '../../domain/models/orders/order-summary.interface';
import { RevisionRequest } from '../../domain/models/orders/revision-request.interface';

@Injectable({ providedIn: 'root' })
export class DataOrdersService {
  private readonly http = inject(HttpClient);

  getTemplates(): Observable<LetterTemplate[]> {
    return this.http.get<LetterTemplate[]>(ApiRoutes.TEMPLATES);
  }

  getOrders(): Observable<OrderSummary[]> {
    return this.http.get<OrderSummary[]>(ApiRoutes.ORDERS);
  }

  getOrder(id: string): Observable<OrderDetail> {
    return this.http.get<OrderDetail>(`${ApiRoutes.ORDERS}/${encodeURIComponent(id)}`);
  }

  createOrder(body: OrderRequest): Observable<Draft> {
    return this.http.post<Draft>(ApiRoutes.ORDERS, body);
  }

  revise(orderId: string, body: RevisionRequest): Observable<Draft> {
    return this.http.post<Draft>(`${ApiRoutes.ORDERS}/${encodeURIComponent(orderId)}/${ORDER_MESSAGES_SEGMENT}`, body);
  }
}
