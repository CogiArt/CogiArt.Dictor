// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DocumentTemplate } from '../../../domain/models/orders/document-template.interface';
import { OrderInput } from '../../../domain/models/orders/order-input.interface';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { OrderInputComponent } from './order-input.component';

const templateOf = (key: string, verbatimAllowed: boolean): DocumentTemplate => ({
  key,
  format: key === 'markdown' ? 'Markdown' : 'Docx',
  nameKey: `templates.${key}.name`,
  descriptionKey: `templates.${key}.description`,
  verbatimAllowed,
});

const TEMPLATES = [templateOf('letter', true), templateOf('offer', false), templateOf('note', true), templateOf('markdown', true)];

describe('OrderInputComponent', () => {
  let fixture: ComponentFixture<OrderInputComponent>;
  let sent: OrderInput[];

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const query = <T extends HTMLElement>(selector: string): T | null => element().querySelector<T>(selector);

  const create = async (modelConfigured: boolean, layout: 'full' | 'bar' = 'full'): Promise<void> => {
    fixture = TestBed.createComponent(OrderInputComponent);
    fixture.componentRef.setInput('layout', layout);
    fixture.componentRef.setInput('templates', TEMPLATES);
    fixture.componentRef.setInput('modelConfigured', modelConfigured);
    sent = [];
    fixture.componentInstance.submitted.subscribe((order) => sent.push(order));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  const type = (text: string): void => {
    fixture.componentInstance.text.set(text);
    fixture.detectChanges();
  };

  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [OrderInputComponent], providers: [englishTranslation()] });
    useEnglish();
  });

  afterEach(() => TestBed.resetTestingModule());

  it('sends a model order without a template and hides the format while the switch is off', async () => {
    await create(true);
    expect(query('#order-input-format')).toBeNull();

    type('Offer to Muster AG');
    query('#order-input-send')?.click();

    expect(sent).toEqual([{ text: 'Offer to Muster AG', verbatim: false, templateKey: null }]);
  });

  it('offers only the formats that allow verbatim text once the switch is on', async () => {
    await create(true);
    query<HTMLInputElement>('#order-input-verbatim')?.click();
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const options = [...(query<HTMLSelectElement>('#order-input-format')?.options ?? [])].map((option) => option.value);
    expect(options).toEqual(['letter', 'note', 'markdown']);

    fixture.componentInstance.templateKey.set('markdown');
    type('# Ticket');
    query('#order-input-send')?.click();
    expect(sent).toEqual([{ text: '# Ticket', verbatim: true, templateKey: 'markdown' }]);
  });

  it('takes every text as written when no model is set up, with the switch on and locked', async () => {
    await create(false);

    expect(query<HTMLInputElement>('#order-input-verbatim')?.disabled).toBe(true);
    expect(query('#order-input-format')).not.toBeNull();
    type('Hallo');
    query('#order-input-send')?.click();
    expect(sent).toEqual([{ text: 'Hallo', verbatim: true, templateKey: 'letter' }]);
  });

  it('sends nothing for an empty text and sends on Ctrl+Enter', async () => {
    await create(true);
    query('#order-input-send')?.click();
    expect(sent).toEqual([]);

    type('Note: call back');
    query('#order-input-text')?.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', ctrlKey: true }));
    expect(sent).toHaveLength(1);
  });

  it('shows microphone and paperclip as not ready yet', async () => {
    await create(true);

    expect(query<HTMLButtonElement>('#order-input-mic')?.disabled).toBe(true);
    expect(query<HTMLButtonElement>('#order-input-attach')?.disabled).toBe(true);
    expect(query('#order-input-mic')?.getAttribute('title')).toContain('coming soon');
  });

  it('hides the switch and sends the plain text of a revision', async () => {
    await create(true);
    fixture.componentRef.setInput('revising', true);
    fixture.detectChanges();

    expect(query('#order-input-verbatim')).toBeNull();
    type('Make it shorter');
    query('#order-input-send')?.click();
    expect(sent).toEqual([{ text: 'Make it shorter', verbatim: false, templateKey: null }]);
  });

  it('in the bar layout shows one line without switch and format, and sends on Enter', async () => {
    await create(true, 'bar');

    expect(query('#order-input-text')).toBeNull();
    expect(query('#order-input-verbatim')).toBeNull();
    expect(query('#order-input-format')).toBeNull();
    expect(query<HTMLButtonElement>('#order-input-mic')?.disabled).toBe(true);
    expect(query<HTMLButtonElement>('#order-input-attach')?.disabled).toBe(true);

    type('Offer to Muster AG');
    query('#order-input-line')?.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
    expect(sent).toEqual([{ text: 'Offer to Muster AG', verbatim: false, templateKey: null }]);
  });

  it('in the bar layout without a model takes the text as written in the first verbatim format', async () => {
    await create(false, 'bar');

    type('Hallo');
    query('#order-input-send')?.click();
    expect(sent).toEqual([{ text: 'Hallo', verbatim: true, templateKey: 'letter' }]);
  });
});
