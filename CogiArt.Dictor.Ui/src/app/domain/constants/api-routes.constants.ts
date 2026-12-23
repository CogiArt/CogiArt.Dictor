// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

export const ApiRoutes = {
  PREFIX: '/api',
  SESSION: '/api/session',
  SESSION_SETUP: '/api/session/setup',
  SESSION_LOGIN: '/api/session/login',
  SESSION_LOGOUT: '/api/session/logout',
  SESSION_PASSWORD: '/api/session/password',
  SIGN_IN_START: '/api/app-link/sign-in/start',
  SIGN_IN_FINISH: '/api/app-link/sign-in/finish',
  MCP_TOKENS: '/api/mcp/tokens',
  TEMPLATES: '/api/templates',
  ORDERS: '/api/orders',
  DRAFTS: '/api/drafts',
  FILINGS: '/api/filings',
  SETTINGS_PROFILE: '/api/settings/profile',
} as const;

export const ORDER_MESSAGES_SEGMENT = 'messages';
export const DRAFT_PREVIEW_SEGMENT = 'preview.pdf';
export const DRAFT_RELEASE_SEGMENT = 'release';
export const DRAFT_DISCARD_SEGMENT = 'discard';
export const DRAFT_PLACEHOLDERS_SEGMENT = 'placeholders';
export const FILING_DOWNLOAD_SEGMENT = 'download';

export const ANONYMOUS_SESSION_ROUTES: readonly string[] = [
  ApiRoutes.SESSION,
  ApiRoutes.SESSION_SETUP,
  ApiRoutes.SESSION_LOGIN,
  ApiRoutes.SESSION_LOGOUT,
  ApiRoutes.SIGN_IN_START,
  ApiRoutes.SIGN_IN_FINISH,
];
