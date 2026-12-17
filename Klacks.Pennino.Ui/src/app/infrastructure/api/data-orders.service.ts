// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * HTTP calls of the orders and the document templates: list, detail, create and revise. Create and revise answer one turn: a
 * question of Pennino or a draft; with a model they wait up to 120 s for the planning call, render and preview on the server.
 */
import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiRoutes, ORDER_MESSAGES_SEGMENT } from '../../domain/constants/api-routes.constants';
import { DocumentTemplate } from '../../domain/models/orders/document-template.interface';
import { OrderDetail } from '../../domain/models/orders/order-detail.interface';
import { OrderRequest } from '../../domain/models/orders/order-request.interface';
import { OrderSummary } from '../../domain/models/orders/order-summary.interface';
import { OrderTurn } from '../../domain/models/orders/order-turn.interface';
import { RevisionRequest } from '../../domain/models/orders/revision-request.interface';

@Injectable({ providedIn: 'root' })
export class DataOrdersService {
  private readonly http = inject(HttpClient);

  getTemplates(): Observable<DocumentTemplate[]> {
    return this.http.get<DocumentTemplate[]>(ApiRoutes.TEMPLATES);
  }

  getOrders(): Observable<OrderSummary[]> {
    return this.http.get<OrderSummary[]>(ApiRoutes.ORDERS);
  }

  getOrder(id: string): Observable<OrderDetail> {
    return this.http.get<OrderDetail>(`${ApiRoutes.ORDERS}/${encodeURIComponent(id)}`);
  }

  createOrder(body: OrderRequest): Observable<OrderTurn> {
    return this.http.post<OrderTurn>(ApiRoutes.ORDERS, body);
  }

  revise(orderId: string, body: RevisionRequest): Observable<OrderTurn> {
    return this.http.post<OrderTurn>(`${ApiRoutes.ORDERS}/${encodeURIComponent(orderId)}/${ORDER_MESSAGES_SEGMENT}`, body);
  }
}
