// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

export interface HelpTopic {
  readonly id: string;
  readonly titleKey: string;
  readonly textKeys: readonly string[];
}
