// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The orders with the state of their current draft, newest first; each row opens the draft card of its order. An order an
 * external AI tool created carries a badge with the label and the last four characters of the tool's key.
 */
import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { OrdersService } from '../../../application/orders/orders.service';
import { apiErrorKey } from '../../../application/shared/api-error.helper';
import { ORDERS_URL } from '../../../domain/constants/app-paths.constants';
import { OrderSummary } from '../../../domain/models/orders/order-summary.interface';
import { DATE_TIME_DISPLAY_FORMAT } from '../../shared/formats/date-formats.constants';
import { ViaToolBadgeComponent } from '../../shared/via-tool-badge/via-tool-badge.component';
import { DRAFT_STATE_KEYS } from './draft-state-keys.constants';

@Component({
  selector: 'app-drafts',
  imports: [TranslateModule, RouterLink, DatePipe, ViaToolBadgeComponent],
  templateUrl: './drafts.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DraftsComponent implements OnInit {
  private readonly orders = inject(OrdersService);

  readonly ordersUrl = ORDERS_URL;
  readonly dateFormat = DATE_TIME_DISPLAY_FORMAT;
  readonly stateKeys = DRAFT_STATE_KEYS;
  readonly list = signal<OrderSummary[] | null>(null);
  readonly errorKey = signal<string | null>(null);

  ngOnInit(): void {
    this.orders.list().subscribe({
      next: (orders) => this.list.set(orders),
      error: (error: unknown) => this.errorKey.set(apiErrorKey(error)),
    });
  }
}
