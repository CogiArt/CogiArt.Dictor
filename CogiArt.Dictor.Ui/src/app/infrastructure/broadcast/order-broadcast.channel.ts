// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The same-origin BroadcastChannel 'dictor': posts that an order was created or got a new turn (an answer or a revision) and
 * reports both from other windows of the same origin as the order id (a channel never hears its own posts). Also carries the two
 * conversation messages between the chat panel and the input bar: the owner started a new conversation in the panel (the bar
 * forgets its current order) and the panel was closed (the bar shows its speech-bubbles command as "show" again). The main window
 * reports the order the owner opened there and that they left it (the bar binds its next input to it, or drops that binding). Where the
 * browser has no BroadcastChannel, posting does nothing and nothing is heard.
 */
import { DestroyRef, inject, Injectable } from '@angular/core';
import { Observable, Subject } from 'rxjs';
import {
  CONVERSATION_CLEARED_MESSAGE,
  FOCUS_RELEASED_MESSAGE,
  ORDER_BROADCAST_CHANNEL,
  ORDER_CHANGED_MESSAGE,
  ORDER_CREATED_MESSAGE,
  ORDER_FOCUSED_MESSAGE,
  PANEL_CLOSED_MESSAGE,
} from '../../domain/constants/order-broadcast.constants';
import { OrderBroadcast } from '../../domain/models/orders/order-broadcast.interface';

const ORDER_MESSAGES: readonly string[] = [ORDER_CREATED_MESSAGE, ORDER_CHANGED_MESSAGE];

function isOrderMessage(data: unknown, types: readonly string[]): data is OrderBroadcast {
  return (
    typeof data === 'object' &&
    data !== null &&
    'type' in data &&
    typeof data.type === 'string' &&
    types.includes(data.type) &&
    'orderId' in data &&
    typeof data.orderId === 'string' &&
    data.orderId !== ''
  );
}

function isMessageOf(data: unknown, type: string): boolean {
  return typeof data === 'object' && data !== null && 'type' in data && data.type === type;
}

@Injectable({ providedIn: 'root' })
export class OrderBroadcastChannel {
  private readonly channel = typeof BroadcastChannel === 'undefined' ? null : new BroadcastChannel(ORDER_BROADCAST_CHANNEL);
  private readonly created = new Subject<string>();
  private readonly cleared = new Subject<void>();
  private readonly closed = new Subject<void>();
  private readonly focused = new Subject<string>();
  private readonly released = new Subject<void>();

  readonly orderTouched: Observable<string> = this.created.asObservable();
  readonly conversationCleared: Observable<void> = this.cleared.asObservable();
  readonly panelClosed: Observable<void> = this.closed.asObservable();
  readonly orderFocused: Observable<string> = this.focused.asObservable();
  readonly focusReleased: Observable<void> = this.released.asObservable();

  constructor() {
    if (this.channel !== null) {
      this.channel.onmessage = (event: MessageEvent<unknown>) => this.receive(event.data);
    }
    inject(DestroyRef).onDestroy(() => this.channel?.close());
  }

  postOrderCreated(orderId: string): void {
    this.postOrderMessage(ORDER_CREATED_MESSAGE, orderId);
  }

  postOrderChanged(orderId: string): void {
    this.postOrderMessage(ORDER_CHANGED_MESSAGE, orderId);
  }

  postOrderFocused(orderId: string): void {
    this.postOrderMessage(ORDER_FOCUSED_MESSAGE, orderId);
  }

  postFocusReleased(): void {
    this.channel?.postMessage({ type: FOCUS_RELEASED_MESSAGE });
  }

  postConversationCleared(): void {
    this.channel?.postMessage({ type: CONVERSATION_CLEARED_MESSAGE });
  }

  postPanelClosed(): void {
    this.channel?.postMessage({ type: PANEL_CLOSED_MESSAGE });
  }

  private receive(data: unknown): void {
    if (isOrderMessage(data, ORDER_MESSAGES)) this.created.next(data.orderId);
    else if (isOrderMessage(data, [ORDER_FOCUSED_MESSAGE])) this.focused.next(data.orderId);
    else if (isMessageOf(data, FOCUS_RELEASED_MESSAGE)) this.released.next();
    else if (isMessageOf(data, CONVERSATION_CLEARED_MESSAGE)) this.cleared.next();
    else if (isMessageOf(data, PANEL_CLOSED_MESSAGE)) this.closed.next();
  }

  private postOrderMessage(type: string, orderId: string): void {
    const message: OrderBroadcast = { type, orderId };
    this.channel?.postMessage(message);
  }
}
