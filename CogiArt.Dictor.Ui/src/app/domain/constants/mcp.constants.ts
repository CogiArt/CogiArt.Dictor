// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The address an external AI tool (MCP) connects to where the page cannot name the API's own (see mcpBaseUrl): the port mirrors the
 * shipped setting Urls of the API (http://127.0.0.1:5090). 127.0.0.1, never localhost: localhost is redirected and clients then drop
 * the token.
 */
export const MCP_PORT = 5090;
export const MCP_PUBLIC_BASE_URL = `http://127.0.0.1:${MCP_PORT}`;
export const MCP_ENDPOINT_URL = `${MCP_PUBLIC_BASE_URL}/mcp`;