// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The answer to creating a key for an external AI tool. plainKey is the key itself: the API shows it only in this answer, and the
 * page holds it only in the dialog that created it (mcp-plain-key.guard.spec.ts).
 */
import { McpVisibility } from './mcp-visibility.type';

export interface McpKeyCreated {
  readonly id: string;
  readonly label: string;
  readonly displaySuffix: string;
  readonly visibility: McpVisibility;
  readonly createdUtc: string;
  readonly expiresUtc: string;
  readonly plainKey: string;
}
