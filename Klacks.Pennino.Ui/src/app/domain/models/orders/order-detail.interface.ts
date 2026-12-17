// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { DraftSummary } from './draft-summary.interface';
import { OrderMessage } from './order-message.interface';
import { OrderState } from './order-state.type';

export interface OrderDetail {
  readonly id: string;
  readonly createdUtc: string;
  readonly subject: string;
  readonly templateKey: string;
  readonly verbatim: boolean;
  readonly state: OrderState;
  readonly currentRound: number;
  readonly messages: readonly OrderMessage[];
  readonly drafts: readonly DraftSummary[];
}
