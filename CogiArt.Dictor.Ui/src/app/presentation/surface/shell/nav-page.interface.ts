// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { Type } from '@angular/core';

export interface NavPage {
  readonly id: string;
  readonly path: string;
  readonly labelKey: string;
  readonly icon: Type<unknown>;
  /** Name of the symbol the house draws for the page; only a page with one is reported to the house. */
  readonly symbol: string;
}
