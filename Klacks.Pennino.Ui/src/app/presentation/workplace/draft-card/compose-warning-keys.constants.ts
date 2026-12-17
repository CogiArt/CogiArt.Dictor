// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { ComposeWarning } from '../../../domain/models/orders/compose-warning.type';

export const COMPOSE_WARNING_KEYS: Readonly<Record<Exclude<ComposeWarning, 'None'>, string>> = {
  ModelFormat: 'draft.warning-model-format',
  ModelTruncated: 'draft.warning-model-truncated',
};
