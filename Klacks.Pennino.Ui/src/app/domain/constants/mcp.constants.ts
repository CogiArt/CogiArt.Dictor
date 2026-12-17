// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The fixed words and numbers of the access for external AI tools (MCP): visibility and state of a key as the API writes them, the
 * limits the texts name (they equal the limits of the API) and the address a tool connects to. The port mirrors the shipped setting
 * Urls of the API (http://127.0.0.1:5090); the page cannot read that setting, so an installation on another port shows a wrong
 * address here and the owner changes it by hand. 127.0.0.1, never localhost: localhost is redirected and clients then drop the key.
 */
import { McpKeyState } from '../models/mcp/mcp-key-state.type';
import { McpVisibility } from '../models/mcp/mcp-visibility.type';

export const McpVisibilityValue = {
  OWN_ORDERS: 'OwnOrders',
  ALL_ORDERS: 'AllOrders',
} as const satisfies Record<string, McpVisibility>;

export const McpKeyStateValue = {
  ACTIVE: 'Active',
  EXPIRED: 'Expired',
  REVOKED: 'Revoked',
} as const satisfies Record<string, McpKeyState>;

export const MCP_KEY_LABEL_MAX_LENGTH = 60;
export const MCP_KEY_LIFETIME_DAYS = 90;
export const MCP_MAX_ACTIVE_KEYS = 10;
export const MCP_PORT = 5090;
export const MCP_ENDPOINT_URL = `http://127.0.0.1:${MCP_PORT}/mcp`;
