// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Page service of the orders: the document templates, the list of orders with their latest draft, one order and a revision (the
 * next owner message of an order, answered by a question or a new draft).
 */
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { DocumentTemplate } from '../../domain/models/orders/document-template.interface';
import { OrderDetail } from '../../domain/models/orders/order-detail.interface';
import { OrderSummary } from '../../domain/models/orders/order-summary.interface';
import { OrderTurn } from '../../domain/models/orders/order-turn.interface';
import { DataOrdersService } from '../../infrastructure/api/data-orders.service';

@Injectable({ providedIn: 'root' })
export class OrdersService {
  private readonly api = inject(DataOrdersService);

  templates(): Observable<DocumentTemplate[]> {
    return this.api.getTemplates();
  }

  list(): Observable<OrderSummary[]> {
    return this.api.getOrders();
  }

  get(id: string): Observable<OrderDetail> {
    return this.api.getOrder(id);
  }

  revise(orderId: string, text: string, confirmInsertedValues = false): Observable<OrderTurn> {
    return this.api.revise(orderId, confirmInsertedValues ? { text, confirmInsertedValues } : { text });
  }
}
