// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { McpVisibility } from './mcp-visibility.type';

export interface CreateMcpKeyRequest {
  readonly label: string;
  readonly visibility: McpVisibility;
}
