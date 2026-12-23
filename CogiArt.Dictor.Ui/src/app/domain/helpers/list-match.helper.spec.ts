// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { OrderSummary } from '../models/orders/order-summary.interface';
import { draftOrders, matchesTerm, orderMatchesFilter } from './list-match.helper';

const order = (changes: Partial<OrderSummary> = {}): OrderSummary => ({
  id: 'o1',
  createdUtc: '2026-12-17T08:00:00Z',
  subject: 'Offerte Muster AG',
  verbatim: false,
  state: 'Open',
  currentRound: 1,
  latestDraft: { id: 'd1', round: 1, state: 'AwaitingRelease', createdUtc: '', templateKey: 'offer', format: 'Docx', previewAvailable: true },
  viaTool: null,
  excerpt: null,
  pendingQuestion: null,
  ...changes,
});

describe('list matching', () => {
  it('finds every word of the term in any field, whatever the case', () => {
    expect(matchesTerm('muster offerte', ['Offerte Muster AG', null])).toBe(true);
    expect(matchesTerm('offerte beispiel', ['Offerte Muster AG'])).toBe(false);
    expect(matchesTerm('  ', ['Offerte'])).toBe(true);
  });

  it('filters by situation, kind and the tool that wrote the order', () => {
    expect(orderMatchesFilter(order(), '')).toBe(true);
    expect(orderMatchesFilter(order(), 'state:release')).toBe(true);
    expect(orderMatchesFilter(order(), 'state:question')).toBe(false);
    expect(orderMatchesFilter(order(), 'kind:offer')).toBe(true);
    expect(orderMatchesFilter(order({ latestDraft: null }), 'kind:offer')).toBe(false);
    expect(orderMatchesFilter(order(), 'via-tool')).toBe(false);
    expect(orderMatchesFilter(order({ viaTool: { label: 'x', displaySuffix: 'abcd' } }), 'via-tool')).toBe(true);
  });

  it('keeps released orders out of the drafts', () => {
    expect(draftOrders([order(), order({ id: 'o2', state: 'Released' })]).map((entry) => entry.id)).toEqual(['o1']);
  });
});
