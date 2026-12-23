// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The same-origin channel that tells every Dictor window about a new order or a new turn of an order (an answer or a revision),
 * for example the input bar telling the chat panel; and between chat panel and bar, that the owner started a new conversation in the
 * panel or closed the panel. The main window tells the bar which order the owner opened there, and that they left it again.
 */
export const ORDER_BROADCAST_CHANNEL = 'dictor';
export const ORDER_CREATED_MESSAGE = 'order-created';
export const ORDER_CHANGED_MESSAGE = 'order-changed';
export const CONVERSATION_CLEARED_MESSAGE = 'conversation-cleared';
export const PANEL_CLOSED_MESSAGE = 'panel-closed';
export const ORDER_FOCUSED_MESSAGE = 'order-focused';
export const FOCUS_RELEASED_MESSAGE = 'focus-released';
