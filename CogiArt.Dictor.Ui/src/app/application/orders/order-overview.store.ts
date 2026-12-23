// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The orders and filed letters as the pages "drafts" and "filed" and the bell of the header show them, loaded once for all of
 * them. The frame asks for them again on every page change and when the window gets the focus; an order another window (the bar in
 * the client) created or continued, or one released, discarded or revised here, is loaded at once. A newer request replaces one still under way, and a failed load keeps what was
 * shown and names the problem.
 */
import { inject, Injectable, signal, WritableSignal } from '@angular/core';
import { catchError, EMPTY, Observable, Subject, switchMap } from 'rxjs';
import { Filing } from '../../domain/models/orders/filing.interface';
import { OrderSummary } from '../../domain/models/orders/order-summary.interface';
import { FilingsService } from '../filings/filings.service';
import { apiErrorKey } from '../shared/api-error.helper';
import { BackgroundRequestsService } from '../shared/background-requests.service';
import { OrderChangesService } from './order-changes.service';
import { OrderPostingService } from './order-posting.service';
import { OrdersService } from './orders.service';

@Injectable({ providedIn: 'root' })
export class OrderOverviewStore {
  private readonly orderPages = inject(OrdersService);
  private readonly filingPages = inject(FilingsService);
  private readonly requests = new Subject<void>();

  readonly orders = signal<OrderSummary[] | null>(null);
  readonly ordersErrorKey = signal<string | null>(null);
  readonly filings = signal<Filing[] | null>(null);
  readonly filingsErrorKey = signal<string | null>(null);

  constructor() {
    this.follow(() => this.orderPages.list(), this.orders, this.ordersErrorKey);
    this.follow(() => this.filingPages.list(), this.filings, this.filingsErrorKey);
    const background = inject(BackgroundRequestsService);
    inject(OrderPostingService).touchedElsewhere.subscribe(() => background.run(() => this.refresh()));
    inject(OrderChangesService).changed.subscribe(() => this.refresh());
  }

  refresh(): void {
    this.requests.next();
  }

  private follow<T>(load: () => Observable<T>, value: WritableSignal<T | null>, errorKey: WritableSignal<string | null>): void {
    this.requests
      .pipe(
        switchMap(() =>
          load().pipe(
            catchError((error: unknown) => {
              errorKey.set(apiErrorKey(error));
              return EMPTY;
            }),
          ),
        ),
      )
      .subscribe((result) => {
        errorKey.set(null);
        value.set(result);
      });
  }
}
