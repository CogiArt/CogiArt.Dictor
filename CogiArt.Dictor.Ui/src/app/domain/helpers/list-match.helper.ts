// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Search and filter of the lists: a text matches when every word of the term stands in one of the fields, without regard to case.
 */
import { Filing } from '../models/orders/filing.interface';
import { OrderSummary } from '../models/orders/order-summary.interface';
import { orderSituationOf } from './order-situation.helper';

export const SITUATION_FILTER_PREFIX = 'state:';
export const KIND_FILTER_PREFIX = 'kind:';
export const VIA_TOOL_FILTER = 'via-tool';

export function matchesTerm(term: string, fields: readonly (string | null | undefined)[]): boolean {
  const words = term.trim().toLocaleLowerCase().split(/\s+/).filter((word) => word !== '');
  const text = fields.filter((field) => !!field).join('\n').toLocaleLowerCase();
  return words.every((word) => text.includes(word));
}

export function orderMatchesFilter(order: OrderSummary, filter: string): boolean {
  if (filter === '') return true;
  if (filter === VIA_TOOL_FILTER) return order.viaTool !== null;
  if (filter.startsWith(SITUATION_FILTER_PREFIX)) return `${SITUATION_FILTER_PREFIX}${orderSituationOf(order)}` === filter;
  return order.latestDraft !== null && `${KIND_FILTER_PREFIX}${order.latestDraft.templateKey}` === filter;
}

/** The orders of the drafts page: everything that is not released yet. */
export function draftOrders(orders: readonly OrderSummary[]): OrderSummary[] {
  return orders.filter((order) => orderSituationOf(order) !== 'released');
}

export function filingMatchesFilter(filing: Filing, filter: string): boolean {
  return filter === '' || `${KIND_FILTER_PREFIX}${filing.templateKey}` === filter;
}

export function filingFields(filing: Filing): (string | null | undefined)[] {
  return [filing.subject, filing.fileName, filing.excerpt];
}
