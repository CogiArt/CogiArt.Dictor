// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { DocumentTemplate } from '../models/orders/document-template.interface';
import { barOrderInput, barTakesAttachments } from './bar-order.helper';

const templateOf = (key: string, verbatimAllowed: boolean): DocumentTemplate => ({
  key,
  format: 'Docx',
  nameKey: `templates.${key}.name`,
  descriptionKey: `templates.${key}.description`,
  verbatimAllowed,
});

const TEMPLATES = [templateOf('offer', false), templateOf('letter', true), templateOf('note', true)];
const FILES = [new File(['x'], 'a.pdf')];

describe('bar order', () => {
  it('sends a model order without a template and with its files', () => {
    expect(barOrderInput('Offer', FILES, TEMPLATES, { modelConfigured: true, revising: false, revisingVerbatim: false })).toEqual({
      text: 'Offer',
      verbatim: false,
      templateKey: null,
      files: FILES,
    });
  });

  it('takes the text as written in the first verbatim format and without files when no model is set up', () => {
    expect(barOrderInput('Hallo', FILES, TEMPLATES, { modelConfigured: false, revising: false, revisingVerbatim: false })).toEqual({
      text: 'Hallo',
      verbatim: true,
      templateKey: 'letter',
      files: [],
    });
  });

  it('sends the plain text of a revision, with files unless the open order is verbatim', () => {
    const open = { modelConfigured: false, revising: true, revisingVerbatim: false };
    expect(barOrderInput('Shorter', FILES, TEMPLATES, open)).toEqual({ text: 'Shorter', verbatim: false, templateKey: null, files: FILES });
    expect(barOrderInput('New', FILES, TEMPLATES, { ...open, revisingVerbatim: true }).files).toEqual([]);
  });

  it('knows whether the order takes attachments', () => {
    expect(barTakesAttachments({ modelConfigured: true, revising: false, revisingVerbatim: false })).toBe(true);
    expect(barTakesAttachments({ modelConfigured: false, revising: false, revisingVerbatim: false })).toBe(false);
    expect(barTakesAttachments({ modelConfigured: false, revising: true, revisingVerbatim: false })).toBe(true);
    expect(barTakesAttachments({ modelConfigured: true, revising: true, revisingVerbatim: true })).toBe(false);
  });
});
