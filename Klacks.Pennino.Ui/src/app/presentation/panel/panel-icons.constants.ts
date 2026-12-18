// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The symbols of the chat panel's head, as in Distill's assistant panel: the bin starts a new conversation (owner's choice
 * 2026-12-18; in the panel nothing is deleted, the bin only hides the visible history) and the cross closes the panel.
 */
import { faTrash, faXmark } from '@fortawesome/free-solid-svg-icons';

export const PANEL_ICONS = {
  clear: faTrash,
  close: faXmark,
} as const;
