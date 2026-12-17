// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { McpKeyState } from './mcp-key-state.type';
import { McpVisibility } from './mcp-visibility.type';

export interface McpKeySummary {
  readonly id: string;
  readonly label: string;
  readonly displaySuffix: string;
  readonly visibility: McpVisibility;
  readonly state: McpKeyState;
  readonly createdUtc: string;
  readonly lastUsedUtc: string | null;
  readonly expiresUtc: string;
  readonly revokedUtc: string | null;
}
