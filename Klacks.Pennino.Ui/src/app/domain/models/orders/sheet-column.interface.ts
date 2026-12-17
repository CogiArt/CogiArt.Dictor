// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { SheetColumnType } from './sheet-column-type.type';

export interface SheetColumn {
  readonly header: string;
  readonly type: SheetColumnType;
  readonly currency?: string | null;
  readonly total?: boolean;
}
