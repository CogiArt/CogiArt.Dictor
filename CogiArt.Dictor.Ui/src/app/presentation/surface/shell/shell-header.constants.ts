// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { OrderSituation } from '../../../domain/models/orders/order-situation.type';

export type ListPage = 'drafts' | 'filed';

export const LIST_TEXT_KEYS: Readonly<Record<ListPage, { readonly search: string; readonly all: string }>> = {
  drafts: { search: 'list.search-drafts', all: 'list.all-drafts' },
  filed: { search: 'list.search-filed', all: 'list.all-filed' },
};

/** The situations the bell reports, with their line. */
export const BELL_LABEL_KEYS: Readonly<Partial<Record<OrderSituation, string>>> = {
  question: 'bell.question',
  release: 'bell.release',
};
