// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Page service of the writing orders: the letter templates, the list of orders with their latest draft, one order, a new order
 * (answers its first draft) and a revision (answers the draft of the new round).
 */
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { Draft } from '../../domain/models/orders/draft.interface';
import { LetterTemplate } from '../../domain/models/orders/letter-template.interface';
import { OrderDetail } from '../../domain/models/orders/order-detail.interface';
import { OrderRequest } from '../../domain/models/orders/order-request.interface';
import { OrderSummary } from '../../domain/models/orders/order-summary.interface';
import { DataOrdersService } from '../../infrastructure/api/data-orders.service';

@Injectable({ providedIn: 'root' })
export class OrdersService {
  private readonly api = inject(DataOrdersService);

  templates(): Observable<LetterTemplate[]> {
    return this.api.getTemplates();
  }

  list(): Observable<OrderSummary[]> {
    return this.api.getOrders();
  }

  get(id: string): Observable<OrderDetail> {
    return this.api.getOrder(id);
  }

  create(request: OrderRequest): Observable<Draft> {
    return this.api.createOrder(request);
  }

  revise(orderId: string, text: string): Observable<Draft> {
    return this.api.revise(orderId, { text });
  }
}
