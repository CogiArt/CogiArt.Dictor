// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Which order the owner has open in the main window, told to the input bar (another window of the same origin) on the channel
 * 'dictor': focus binds the next input of the bar to that order, release drops that binding again. The channel does not deliver to the
 * sending document, so the bar in the bar dock of the same document reads shownHere instead: the order the page shows (orderId null:
 * none, the next text starts a new order). showHere sets only that, for a page that shows an order without telling other windows.
 */
import { inject, Injectable, signal } from '@angular/core';
import { Observable } from 'rxjs';
import { OrderBroadcastChannel } from '../../infrastructure/broadcast/order-broadcast.channel';

@Injectable({ providedIn: 'root' })
export class OrderFocusService {
  private readonly channel = inject(OrderBroadcastChannel);

  readonly focusedElsewhere: Observable<string> = this.channel.orderFocused;
  readonly releasedElsewhere: Observable<void> = this.channel.focusReleased;

  private readonly shown = signal<{ readonly orderId: string | null } | null>(null);
  readonly shownHere = this.shown.asReadonly();

  showHere(orderId: string | null): void {
    this.shown.set({ orderId });
  }

  focus(orderId: string): void {
    this.showHere(orderId);
    this.channel.postOrderFocused(orderId);
  }

  release(): void {
    this.showHere(null);
    this.channel.postFocusReleased();
  }
}
