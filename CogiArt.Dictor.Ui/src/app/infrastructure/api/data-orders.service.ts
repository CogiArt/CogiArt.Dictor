// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * HTTP calls of the orders and the document templates: list, detail, create and revise. Create and revise answer one turn: a
 * question of Dictor or a draft; with a model they wait up to 120 s for the planning call, render and preview on the server. Without
 * files they send JSON; with files multipart/form-data (the fields of the body and every file in the field "files"). A revision can
 * carry the owner's consent that values typed in for placeholders go to the model (confirmInsertedValues).
 */
import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiRoutes, ORDER_MESSAGES_SEGMENT } from '../../domain/constants/api-routes.constants';
import { ATTACHMENT_FIELD } from '../../domain/constants/attachment-limits.constants';
import { DocumentTemplate } from '../../domain/models/orders/document-template.interface';
import { OrderDetail } from '../../domain/models/orders/order-detail.interface';
import { OrderRequest } from '../../domain/models/orders/order-request.interface';
import { OrderSummary } from '../../domain/models/orders/order-summary.interface';
import { OrderTurn } from '../../domain/models/orders/order-turn.interface';
import { RevisionRequest } from '../../domain/models/orders/revision-request.interface';

const CONFIRM_INSERTED_VALUES_FIELD = 'confirmInsertedValues';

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

  deleteConversation(id: string): Observable<void> {
    return this.http.delete<void>(`${ApiRoutes.ORDERS}/${encodeURIComponent(id)}/conversation`);
  }

  createOrder(body: OrderRequest, files: readonly File[] = []): Observable<OrderTurn> {
    if (files.length === 0) return this.http.post<OrderTurn>(ApiRoutes.ORDERS, body);
    const form = this.form(body.text, files);
    form.append('verbatim', String(body.verbatim));
    if (body.templateKey !== null) form.append('templateKey', body.templateKey);
    return this.http.post<OrderTurn>(ApiRoutes.ORDERS, form);
  }

  revise(orderId: string, body: RevisionRequest, files: readonly File[] = []): Observable<OrderTurn> {
    const url = `${ApiRoutes.ORDERS}/${encodeURIComponent(orderId)}/${ORDER_MESSAGES_SEGMENT}`;
    if (files.length === 0) return this.http.post<OrderTurn>(url, body);
    const form = this.form(body.text, files);
    if (body.confirmInsertedValues) form.append(CONFIRM_INSERTED_VALUES_FIELD, String(true));
    return this.http.post<OrderTurn>(url, form);
  }

  private form(text: string, files: readonly File[]): FormData {
    const form = new FormData();
    form.append('text', text);
    for (const file of files) form.append(ATTACHMENT_FIELD, file, file.name);
    return form;
  }
}
