// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { Filing } from '../models/orders/filing.interface';
import { OrderSummary } from '../models/orders/order-summary.interface';
import { approvedRecently, localDayKey, ordersPerDay, recentDrafts, unfinishedOrders } from './overview.helper';

const NOW = new Date(2027, 0, 14, 12, 0);
const at = (day: number, hour = 9): string => new Date(2027, 0, day, hour, 0).toISOString();

const order = (id: string, over: Partial<OrderSummary> = {}, draftAt: string | null = null, state = 'AwaitingRelease'): OrderSummary => ({
  id,
  createdUtc: at(14),
  subject: id,
  verbatim: false,
  state: 'Open',
  currentRound: 1,
  latestDraft:
    draftAt === null
      ? null
      : { id: `d-${id}`, round: 1, state: state as 'AwaitingRelease', createdUtc: draftAt, templateKey: 'letter', format: 'Docx', previewAvailable: true },
  viaTool: null,
  pendingQuestion: null,
  excerpt: null,
  ...over,
});

const filing = (filedUtc: string): Filing => ({ filedUtc }) as Filing;

describe('overview figures', () => {
  it('counts as unfinished what is neither released nor discarded', () => {
    const orders = [
      order('waiting', {}, at(14)),
      order('question', { state: 'AwaitingAnswer' }),
      order('released', { state: 'Released' }, at(14), 'Released'),
      order('discarded', {}, at(14), 'Discarded'),
    ];

    expect(unfinishedOrders(orders).map((entry) => entry.id)).toEqual(['waiting', 'question']);
  });

  it('counts the approvals of today and the six days before', () => {
    expect(approvedRecently([filing(at(14)), filing(at(8, 0)), filing(at(7, 23))], NOW)).toBe(2);
  });

  it('counts the orders of each of the last 14 local days, the oldest first, released ones too', () => {
    const days = ordersPerDay(
      [order('a', { createdUtc: at(14) }), order('b', { createdUtc: at(1, 0), state: 'Released' }), order('c', { createdUtc: at(1, 23) }), order('old', { createdUtc: new Date(2026, 11, 31).toISOString() })],
      NOW,
    );

    expect(days).toHaveLength(14);
    expect(days[0]).toEqual({ dayKey: '2027-01-01', count: 2 });
    expect(days[13]).toEqual({ dayKey: '2027-01-14', count: 1 });
    expect(days.reduce((sum, day) => sum + day.count, 0)).toBe(3);
  });

  it('lists the five latest written drafts of unfinished orders, the newest first', () => {
    const orders = [1, 2, 3, 4, 5, 6].map((day) => order(`o${day}`, {}, at(day)));
    orders.push(order('no-draft', { state: 'AwaitingAnswer' }), order('done', { state: 'Released' }, at(14), 'Released'));

    expect(recentDrafts(orders).map((entry) => entry.id)).toEqual(['o6', 'o5', 'o4', 'o3', 'o2']);
  });

  it('names a day by the local calendar', () => {
    expect(localDayKey(new Date(2027, 0, 5, 23, 59))).toBe('2027-01-05');
  });
});
