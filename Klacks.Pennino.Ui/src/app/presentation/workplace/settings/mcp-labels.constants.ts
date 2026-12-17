// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The i18n keys of the state and the visibility of a key for external AI tools, written out in full so the i18n guard sees them.
 */
import { McpKeyState } from '../../../domain/models/mcp/mcp-key-state.type';
import { McpVisibility } from '../../../domain/models/mcp/mcp-visibility.type';

export const MCP_KEY_STATE_KEYS: Readonly<Record<McpKeyState, string>> = {
  Active: 'settings.mcp.state-active',
  Expired: 'settings.mcp.state-expired',
  Revoked: 'settings.mcp.state-revoked',
};

export const MCP_VISIBILITY_KEYS: Readonly<Record<McpVisibility, string>> = {
  OwnOrders: 'settings.mcp.visibility-own',
  AllOrders: 'settings.mcp.visibility-all',
};
