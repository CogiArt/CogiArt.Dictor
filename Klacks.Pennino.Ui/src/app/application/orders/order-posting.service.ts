// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Posts a new order (shared by the answer window /w and, later, the input bar /bar) and, after the API accepted it, tells every
 * other window of the same origin about it on the channel 'pennino'. Also reports orders that other windows created.
 */
import { inject, Injectable } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { OrderInput } from '../../domain/models/orders/order-input.interface';
import { OrderTurn } from '../../domain/models/orders/order-turn.interface';
import { DataOrdersService } from '../../infrastructure/api/data-orders.service';
import { OrderBroadcastChannel } from '../../infrastructure/broadcast/order-broadcast.channel';

@Injectable({ providedIn: 'root' })
export class OrderPostingService {
  private readonly api = inject(DataOrdersService);
  private readonly channel = inject(OrderBroadcastChannel);

  readonly createdElsewhere: Observable<string> = this.channel.orderCreated;

  post(order: OrderInput): Observable<OrderTurn> {
    return this.api
      .createOrder({ text: order.text, verbatim: order.verbatim, templateKey: order.verbatim ? order.templateKey : null })
      .pipe(tap((turn) => this.channel.postOrderCreated(turn.orderId)));
  }
}
