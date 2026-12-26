// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { KcToastKind } from '@cogiart/common/frame';

export interface Toast {
  readonly id: number;
  readonly kind: KcToastKind;
  readonly textOrTpl: string;
}
