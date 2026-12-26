// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Page service of the orders: the document templates, the list of orders with their latest draft, one order and a revision (the
 * next owner message of an order, answered by a question or a new draft). Inside another page the consent for typed-in values is given in
 * Dictor's own window first.
 */
import { inject, Injectable } from '@angular/core';
import { Observable, switchMap } from 'rxjs';
import { CONFIRM_VALUES_PREFIX } from '../../domain/constants/confirm-references.constants';
import { DocumentTemplate } from '../../domain/models/orders/document-template.interface';
import { OrderDetail } from '../../domain/models/orders/order-detail.interface';
import { OrderSummary } from '../../domain/models/orders/order-summary.interface';
import { OrderTurn } from '../../domain/models/orders/order-turn.interface';
import { DataOrdersService } from '../../infrastructure/api/data-orders.service';
import { OwnWindowConfirmService } from '../shared/own-window-confirm.service';

@Injectable({ providedIn: 'root' })
export class OrdersService {
  private readonly api = inject(DataOrdersService);
  private readonly ownWindow = inject(OwnWindowConfirmService);

  templates(): Observable<DocumentTemplate[]> {
    return this.api.getTemplates();
  }

  list(): Observable<OrderSummary[]> {
    return this.api.getOrders();
  }

  get(id: string): Observable<OrderDetail> {
    return this.api.getOrder(id);
  }

  /** Deletes the texts and attached files of an order; its drafts and filed documents stay. */
  deleteConversation(id: string): Observable<void> {
    return this.api.deleteConversation(id);
  }

  revise(orderId: string, text: string, confirmInsertedValues = false): Observable<OrderTurn> {
    return confirmInsertedValues
      ? this.ownWindow.ask(CONFIRM_VALUES_PREFIX + orderId).pipe(switchMap(() => this.api.revise(orderId, { text, confirmInsertedValues })))
      : this.api.revise(orderId, { text });
  }
}
