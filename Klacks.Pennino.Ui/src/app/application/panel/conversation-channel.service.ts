// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * What the chat panel /panel and the input bar /bar tell each other on the channel 'pennino' besides the orders: the owner started a
 * new conversation in the panel (startNew; the bar hears it as clearedElsewhere and forgets its current order, so the next text starts
 * a new order) and the panel was closed (reportClosed; the bar hears it as closedElsewhere and shows its speech-bubbles command as
 * "show" again). Nothing is deleted anywhere; the orders stay on the server.
 */
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { OrderBroadcastChannel } from '../../infrastructure/broadcast/order-broadcast.channel';

@Injectable({ providedIn: 'root' })
export class ConversationChannelService {
  private readonly channel = inject(OrderBroadcastChannel);

  readonly clearedElsewhere: Observable<void> = this.channel.conversationCleared;
  readonly closedElsewhere: Observable<void> = this.channel.panelClosed;

  startNew(): void {
    this.channel.postConversationCleared();
  }

  reportClosed(): void {
    this.channel.postPanelClosed();
  }
}
