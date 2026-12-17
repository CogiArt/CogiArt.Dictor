// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The same-origin BroadcastChannel 'pennino': posts that an order was created or got a new turn (an answer or a revision) and
 * reports both from other windows of the same origin as the order id (a channel never hears its own posts). Where the browser has
 * no BroadcastChannel, posting does nothing and nothing is heard.
 */
import { DestroyRef, inject, Injectable } from '@angular/core';
import { Observable, Subject } from 'rxjs';
import { ORDER_BROADCAST_CHANNEL, ORDER_CHANGED_MESSAGE, ORDER_CREATED_MESSAGE } from '../../domain/constants/order-broadcast.constants';
import { OrderBroadcast } from '../../domain/models/orders/order-broadcast.interface';

const KNOWN_MESSAGES: readonly string[] = [ORDER_CREATED_MESSAGE, ORDER_CHANGED_MESSAGE];

function isOrderMessage(data: unknown): data is OrderBroadcast {
  return (
    typeof data === 'object' &&
    data !== null &&
    'type' in data &&
    typeof data.type === 'string' &&
    KNOWN_MESSAGES.includes(data.type) &&
    'orderId' in data &&
    typeof data.orderId === 'string' &&
    data.orderId !== ''
  );
}

@Injectable({ providedIn: 'root' })
export class OrderBroadcastChannel {
  private readonly channel = typeof BroadcastChannel === 'undefined' ? null : new BroadcastChannel(ORDER_BROADCAST_CHANNEL);
  private readonly created = new Subject<string>();

  readonly orderTouched: Observable<string> = this.created.asObservable();

  constructor() {
    if (this.channel !== null) {
      this.channel.onmessage = (event: MessageEvent<unknown>) => {
        if (isOrderMessage(event.data)) this.created.next(event.data.orderId);
      };
    }
    inject(DestroyRef).onDestroy(() => this.channel?.close());
  }

  postOrderCreated(orderId: string): void {
    this.postMessage(ORDER_CREATED_MESSAGE, orderId);
  }

  postOrderChanged(orderId: string): void {
    this.postMessage(ORDER_CHANGED_MESSAGE, orderId);
  }

  private postMessage(type: string, orderId: string): void {
    const message: OrderBroadcast = { type, orderId };
    this.channel?.postMessage(message);
  }
}
