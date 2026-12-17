// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

export const ApiRoutes = {
  PREFIX: '/api',
  SESSION: '/api/session',
  SESSION_SETUP: '/api/session/setup',
  SESSION_LOGIN: '/api/session/login',
  SESSION_LOGOUT: '/api/session/logout',
  TEMPLATES: '/api/templates',
  ORDERS: '/api/orders',
  DRAFTS: '/api/drafts',
  FILINGS: '/api/filings',
  SETTINGS_LLM: '/api/settings/llm',
  SETTINGS_LLM_TEST: '/api/settings/llm/test',
  SETTINGS_PROFILE: '/api/settings/profile',
  MCP_KEYS: '/api/mcp/tokens',
} as const;

export const ORDER_MESSAGES_SEGMENT = 'messages';
export const DRAFT_PREVIEW_SEGMENT = 'preview.pdf';
export const DRAFT_RELEASE_SEGMENT = 'release';
export const DRAFT_DISCARD_SEGMENT = 'discard';
export const FILING_DOWNLOAD_SEGMENT = 'download';

export const ANONYMOUS_SESSION_ROUTES: readonly string[] = [
  ApiRoutes.SESSION,
  ApiRoutes.SESSION_SETUP,
  ApiRoutes.SESSION_LOGIN,
  ApiRoutes.SESSION_LOGOUT,
];
