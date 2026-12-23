// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Where an order stands, as far as the owner is concerned: a question of Dictor is open, a draft waits to be released, it is
 * released, its draft was discarded, or there is no draft to act on.
 */
import { OrderSituation } from '../models/orders/order-situation.type';
import { OrderSummary } from '../models/orders/order-summary.interface';

export function orderSituationOf(order: OrderSummary): OrderSituation {
  if (order.state === 'AwaitingAnswer') return 'question';
  if (order.state === 'Released') return 'released';
  if (order.latestDraft?.state === 'AwaitingRelease') return 'release';
  if (order.latestDraft?.state === 'Discarded') return 'discarded';
  return 'open';
}
