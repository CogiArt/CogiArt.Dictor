// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { DraftState } from '../../../domain/models/orders/draft-state.type';

export const DRAFT_STATE_KEYS: Readonly<Record<DraftState, string>> = {
  AwaitingRelease: 'draft.state-awaiting',
  Released: 'draft.state-released',
  Superseded: 'draft.state-superseded',
  Discarded: 'draft.state-discarded',
};
