// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { Attachment } from './attachment.interface';
import { Draft } from './draft.interface';
import { OrderState } from './order-state.type';

export interface OrderTurn {
  readonly orderId: string;
  readonly state: OrderState;
  readonly round: number;
  readonly question: string | null;
  readonly draft: Draft | null;
  readonly attachments: readonly Attachment[];
}
