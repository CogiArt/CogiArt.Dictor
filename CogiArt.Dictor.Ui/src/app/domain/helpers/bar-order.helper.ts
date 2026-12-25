// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Builds the order the input bar sends from what the field shows: a model order carries no template, without a model the text is taken
 * as written in the first format that allows it, and a revision of an open order sends the plain text. Attachments go only with a model
 * order, or with a revision of an order that is not verbatim. A new text the owner wants taken as written (verbatimChosen) goes like one
 * without a model, in the chosen format.
 * @param text - The text of the field
 * @param files - The attached files
 * @param templates - The document templates; those that allow verbatim text can take the text as written
 * @param state - Whether a model is set up, whether the text revises an open order and whether that order is verbatim
 */
import { DocumentTemplate } from '../models/orders/document-template.interface';
import { BarOrderState } from '../models/orders/bar-order-state.interface';
import { OrderInput } from '../models/orders/order-input.interface';

export function barTakesAttachments(state: BarOrderState): boolean {
  return state.revising ? !state.revisingVerbatim : state.modelConfigured && !state.verbatimChosen;
}

export function barOrderInput(text: string, files: readonly File[], templates: readonly DocumentTemplate[], state: BarOrderState): OrderInput {
  const verbatim = !state.revising && (!state.modelConfigured || state.verbatimChosen === true);
  const allowed = templates.filter((template) => template.verbatimAllowed);
  const chosen = allowed.find((template) => template.key === state.templateKey) ?? allowed[0];
  return {
    text,
    verbatim,
    templateKey: verbatim ? (chosen?.key ?? '') : null,
    files: barTakesAttachments(state) ? files : [],
  };
}
