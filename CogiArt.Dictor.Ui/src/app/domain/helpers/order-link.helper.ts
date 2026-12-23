// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Where an order leads: an open question into the conversation /w of the order, everything else to its draft card.
 */
import { ORDER_QUERY_PARAMETER, ORDERS_URL, WINDOW_URL } from '../constants/app-paths.constants';
import { OrderSummary } from '../models/orders/order-summary.interface';
import { orderSituationOf } from './order-situation.helper';

export function orderLinkOf(order: OrderSummary): { path: string; query: Record<string, string> | null } {
  return orderSituationOf(order) === 'question'
    ? { path: WINDOW_URL, query: { [ORDER_QUERY_PARAMETER]: order.id } }
    : { path: `${ORDERS_URL}/${order.id}`, query: null };
}
