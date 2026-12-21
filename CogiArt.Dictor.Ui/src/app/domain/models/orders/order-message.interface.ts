// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { Attachment } from './attachment.interface';
import { MessageAuthor } from './message-author.type';
import { ViaTool } from './via-tool.interface';

export interface OrderMessage {
  readonly round: number;
  readonly author: MessageAuthor;
  readonly text: string;
  readonly createdUtc: string;
  readonly attachments: readonly Attachment[];
  readonly viaTool: ViaTool | null;
}
