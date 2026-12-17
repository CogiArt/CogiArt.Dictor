// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The same-origin BroadcastChannel 'pennino': posts that an order was created and reports the orders created in other windows of
 * the same origin (a channel never hears its own posts). Where the browser has no BroadcastChannel, posting does nothing and
 * nothing is heard.
 */
import { DestroyRef, inject, Injectable } from '@angular/core';
import { Observable, Subject } from 'rxjs';
import { ORDER_BROADCAST_CHANNEL, ORDER_CREATED_MESSAGE } from '../../domain/constants/order-broadcast.constants';
import { OrderBroadcast } from '../../domain/models/orders/order-broadcast.interface';

function isOrderCreated(data: unknown): data is OrderBroadcast {
  return (
    typeof data === 'object' &&
    data !== null &&
    'type' in data &&
    data.type === ORDER_CREATED_MESSAGE &&
    'orderId' in data &&
    typeof data.orderId === 'string' &&
    data.orderId !== ''
  );
}

@Injectable({ providedIn: 'root' })
export class OrderBroadcastChannel {
  private readonly channel = typeof BroadcastChannel === 'undefined' ? null : new BroadcastChannel(ORDER_BROADCAST_CHANNEL);
  private readonly created = new Subject<string>();

  readonly orderCreated: Observable<string> = this.created.asObservable();

  constructor() {
    if (this.channel !== null) {
      this.channel.onmessage = (event: MessageEvent<unknown>) => {
        if (isOrderCreated(event.data)) this.created.next(event.data.orderId);
      };
    }
    inject(DestroyRef).onDestroy(() => this.channel?.close());
  }

  postOrderCreated(orderId: string): void {
    const message: OrderBroadcast = { type: ORDER_CREATED_MESSAGE, orderId };
    this.channel?.postMessage(message);
  }
}
