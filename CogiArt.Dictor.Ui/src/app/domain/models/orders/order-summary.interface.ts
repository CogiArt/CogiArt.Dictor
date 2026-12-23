// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { DraftSummary } from './draft-summary.interface';
import { OrderState } from './order-state.type';
import { ViaTool } from './via-tool.interface';

export interface OrderSummary {
  readonly id: string;
  readonly createdUtc: string;
  readonly subject: string;
  readonly verbatim: boolean;
  readonly state: OrderState;
  readonly currentRound: number;
  readonly latestDraft: DraftSummary | null;
  readonly viaTool: ViaTool | null;
  readonly pendingQuestion: string | null;
  readonly excerpt: string | null;
}
