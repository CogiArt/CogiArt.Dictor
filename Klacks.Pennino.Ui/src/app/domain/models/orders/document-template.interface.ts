// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { DraftFormat } from './draft-format.type';

export interface DocumentTemplate {
  readonly key: string;
  readonly format: DraftFormat;
  readonly nameKey: string;
  readonly descriptionKey: string;
  readonly verbatimAllowed: boolean;
}
