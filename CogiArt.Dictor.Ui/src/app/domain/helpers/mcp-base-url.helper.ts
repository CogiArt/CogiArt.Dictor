// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The base address an external AI tool connects to: the page's own origin when the page comes over https from a server, else the
 * address of the API on this computer (MCP_PUBLIC_BASE_URL), which is not the page's origin under the development server or inside
 * the desktop shell.
 * @param page - The address of the page (window.location)
 */
import { LOCAL_HOSTS } from '../constants/local-hosts.constants';
import { MCP_PUBLIC_BASE_URL } from '../constants/mcp.constants';

const SECURE_PROTOCOL = 'https:';

export const mcpBaseUrl = (page: { protocol: string; hostname: string; origin: string }): string =>
  page.protocol === SECURE_PROTOCOL && !LOCAL_HOSTS.includes(page.hostname) ? page.origin : MCP_PUBLIC_BASE_URL;
