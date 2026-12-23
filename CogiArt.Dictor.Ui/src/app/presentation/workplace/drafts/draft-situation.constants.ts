// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { OrderSituation } from '../../../domain/models/orders/order-situation.type';

/** The label of an order's situation; null where there is nothing to say. */
export const SITUATION_LABEL_KEYS: Readonly<Record<OrderSituation, string | null>> = {
  question: 'drafts.awaiting-answer',
  release: 'draft.state-awaiting',
  released: 'draft.state-released',
  discarded: 'draft.state-discarded',
  open: null,
};

export const SITUATION_TODO_KEYS: Readonly<Record<OrderSituation, string>> = {
  question: 'drafts.todo-answer',
  release: 'drafts.todo-release',
  released: 'drafts.todo-none',
  discarded: 'drafts.todo-new-text',
  open: 'drafts.todo-new-text',
};

/** The situations that wait for the owner: they stand out on the card. */
export const ATTENTION_SITUATIONS: readonly OrderSituation[] = ['question', 'release'];
