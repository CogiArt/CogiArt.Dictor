// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * What the input bar in the bar dock of the browser and the page in the same document tell each other (the BroadcastChannel does not
 * deliver to its own document). The bar says that a turn is on its way (busy), that an order was accepted (accepted) or refused
 * (refused); the answer window asks for the cursor in the bar (focusRequested). A page that opens only after the turn takes the note
 * about a cut attachment with takeCut.
 * @param busy - True while the bar waits for the answer to a turn
 */
import { Injectable, signal } from '@angular/core';
import { Observable, Subject } from 'rxjs';
import { OrderTurn } from '../../domain/models/orders/order-turn.interface';

@Injectable({ providedIn: 'root' })
export class DockedBarService {
  private readonly acceptedTurns = new Subject<OrderTurn>();
  private readonly refusedTurns = new Subject<unknown>();
  private readonly focusRequests = new Subject<void>();
  private cutOrderId: string | null = null;

  readonly busy = signal(false);
  readonly accepted: Observable<OrderTurn> = this.acceptedTurns.asObservable();
  readonly refused: Observable<unknown> = this.refusedTurns.asObservable();
  readonly focusRequested: Observable<void> = this.focusRequests.asObservable();

  reportAccepted(turn: OrderTurn): void {
    this.cutOrderId = turn.attachments.some((attachment) => attachment.truncated) ? turn.orderId : null;
    this.acceptedTurns.next(turn);
  }

  reportRefused(error: unknown): void {
    this.refusedTurns.next(error);
  }

  requestFocus(): void {
    this.focusRequests.next();
  }

  takeCut(orderId: string): boolean {
    if (this.cutOrderId !== orderId) return false;
    this.cutOrderId = null;
    return true;
  }
}