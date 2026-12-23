// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Which order the owner has open in the main window, told to the input bar (another window of the same origin) on the channel
 * 'dictor': focus binds the next input of the bar to that order, release drops that binding again.
 */
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { OrderBroadcastChannel } from '../../infrastructure/broadcast/order-broadcast.channel';

@Injectable({ providedIn: 'root' })
export class OrderFocusService {
  private readonly channel = inject(OrderBroadcastChannel);

  readonly focusedElsewhere: Observable<string> = this.channel.orderFocused;
  readonly releasedElsewhere: Observable<void> = this.channel.focusReleased;

  focus(orderId: string): void {
    this.channel.postOrderFocused(orderId);
  }

  release(): void {
    this.channel.postFocusReleased();
  }
}
