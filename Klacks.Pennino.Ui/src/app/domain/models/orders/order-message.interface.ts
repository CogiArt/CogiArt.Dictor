// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { MessageAuthor } from './message-author.type';

export interface OrderMessage {
  readonly round: number;
  readonly author: MessageAuthor;
  readonly text: string;
  readonly createdUtc: string;
}
