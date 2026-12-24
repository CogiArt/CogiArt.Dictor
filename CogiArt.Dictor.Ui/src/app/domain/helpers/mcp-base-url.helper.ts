// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The base address an external AI tool connects to: the address the page itself comes from, which is the API's (a server over https,
 * or this computer on whatever port the installation listens; the desktop shell's windows load from there too). Under the
 * development server, whose port serves no tools, and for any other page it is the shipped address (MCP_PUBLIC_BASE_URL).
 * localhost is written as 127.0.0.1: it is redirected there and clients then drop the token.
 * @param page - The address of the page (window.location)
 * @param development - True under the development server
 */
import { LOCAL_HOSTS } from '../constants/local-hosts.constants';
import { MCP_PUBLIC_BASE_URL } from '../constants/mcp.constants';

const SECURE_PROTOCOL = 'https:';
const REDIRECTED_HOST = 'localhost';
const CANONICAL_HOST = '127.0.0.1';

export const mcpBaseUrl = (page: { protocol: string; hostname: string; origin: string }, development: boolean): string => {
  if (LOCAL_HOSTS.includes(page.hostname)) {
    if (development) return MCP_PUBLIC_BASE_URL;
    return page.hostname === REDIRECTED_HOST ? page.origin.replace(REDIRECTED_HOST, CANONICAL_HOST) : page.origin;
  }
  return page.protocol === SECURE_PROTOCOL ? page.origin : MCP_PUBLIC_BASE_URL;
};

/** True where the address is the shipped one, whose port the owner may have to change, and not the page's own. */
export const isMcpPortAssumed = (page: { protocol: string; hostname: string; origin: string }, development: boolean): boolean =>
  LOCAL_HOSTS.includes(page.hostname) ? development : page.protocol !== SECURE_PROTOCOL;
