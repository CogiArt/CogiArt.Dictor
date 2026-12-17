// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The same-origin channel that tells every Pennino window about a new order or a new turn of an order (an answer or a revision),
 * for example the input bar telling the answer window.
 */
export const ORDER_BROADCAST_CHANNEL = 'pennino';
export const ORDER_CREATED_MESSAGE = 'order-created';
export const ORDER_CHANGED_MESSAGE = 'order-changed';
