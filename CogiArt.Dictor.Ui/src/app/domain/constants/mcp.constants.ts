// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The address an external AI tool (MCP) connects to. The port mirrors the shipped setting Urls of the API (http://127.0.0.1:5090); the
 * page cannot read that setting, so an installation on another port shows a wrong address here and the owner changes it by hand.
 * 127.0.0.1, never localhost: localhost is redirected and clients then drop the token. The same base address is given to the token
 * card of CogiArt.Common, whose own fallback (the page's origin) would be the shell's address inside the desktop shell.
 */
export const MCP_PORT = 5090;
export const MCP_PUBLIC_BASE_URL = `http://127.0.0.1:${MCP_PORT}`;
export const MCP_ENDPOINT_URL = `${MCP_PUBLIC_BASE_URL}/mcp`;