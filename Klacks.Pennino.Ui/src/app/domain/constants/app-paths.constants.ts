// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

export const AppPaths = {
  SETUP: 'setup',
  LOGIN: 'login',
  NEW_ORDER: 'new',
  DRAFTS: 'drafts',
  ORDERS: 'orders',
  FILED: 'filed',
  SETTINGS: 'settings',
  HELP: 'help',
} as const;

export const ORDER_ID_PARAMETER = 'id';
export const DEFAULT_SIGNED_IN_URL = '/new';
export const LOGIN_URL = '/login';
export const SETUP_URL = '/setup';
export const SETTINGS_URL = '/settings';
export const HELP_URL = '/help';
export const ORDERS_URL = '/orders';
export const RETURN_URL_PARAMETER = 'returnUrl';
