// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The figures of the overview page, all taken from the orders and filed letters as the API lists them: which orders are unfinished
 * (neither released nor discarded), how many letters were approved (filed) lately, how many orders were created on each of the last
 * days, and the drafts written last. Days are local calendar days, today included. An order has no time of its last change; its latest
 * draft's creation time stands for it.
 */
import type { KcDayCount } from '@cogiart/common/overview';
import { Filing } from '../models/orders/filing.interface';
import { OrderSummary } from '../models/orders/order-summary.interface';
import { draftOrders } from './list-match.helper';
import { orderSituationOf } from './order-situation.helper';

export const APPROVED_DAYS = 7;
export const CHART_DAYS = 14;
export const RECENT_DRAFT_COUNT = 5;

export function localDayKey(date: Date): string {
  const two = (value: number): string => String(value).padStart(2, '0');
  return `${date.getFullYear()}-${two(date.getMonth() + 1)}-${two(date.getDate())}`;
}

/** The local days up to today, the oldest first. */
function lastDays(now: Date, count: number): string[] {
  return Array.from({ length: count }, (_, index) =>
    localDayKey(new Date(now.getFullYear(), now.getMonth(), now.getDate() - (count - 1 - index))),
  );
}

export function unfinishedOrders(orders: readonly OrderSummary[]): OrderSummary[] {
  return draftOrders(orders).filter((order) => orderSituationOf(order) !== 'discarded');
}

export function approvedRecently(filings: readonly Filing[], now: Date): number {
  const days = new Set(lastDays(now, APPROVED_DAYS));
  return filings.filter((filing) => days.has(localDayKey(new Date(filing.filedUtc)))).length;
}

export function ordersPerDay(orders: readonly OrderSummary[], now: Date): KcDayCount[] {
  const counts = new Map(lastDays(now, CHART_DAYS).map((day) => [day, 0]));
  for (const order of orders) {
    const day = localDayKey(new Date(order.createdUtc));
    const count = counts.get(day);
    if (count !== undefined) counts.set(day, count + 1);
  }
  return [...counts].map(([dayKey, count]) => ({ dayKey, count }));
}

export function recentDrafts(orders: readonly OrderSummary[]): OrderSummary[] {
  const written = (order: OrderSummary): number => Date.parse(order.latestDraft!.createdUtc);
  return unfinishedOrders(orders)
    .filter((order) => order.latestDraft !== null)
    .sort((left, right) => written(right) - written(left))
    .slice(0, RECENT_DRAFT_COUNT);
}
