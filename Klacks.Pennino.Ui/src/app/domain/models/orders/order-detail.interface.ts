// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { DraftSummary } from './draft-summary.interface';
import { OrderMessage } from './order-message.interface';
import { OrderState } from './order-state.type';

export interface OrderDetail {
  readonly id: string;
  readonly createdUtc: string;
  readonly templateKey: string;
  readonly subject: string;
  readonly sender: string;
  readonly recipient: string;
  readonly place: string;
  readonly salutation: string;
  readonly closing: string;
  readonly signature: string;
  readonly useModel: boolean;
  readonly state: OrderState;
  readonly currentRound: number;
  readonly messages: readonly OrderMessage[];
  readonly drafts: readonly DraftSummary[];
}
