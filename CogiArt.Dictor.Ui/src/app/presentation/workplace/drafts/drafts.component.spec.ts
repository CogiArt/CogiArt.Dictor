// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { LanguageService } from '@cogiart/common/language';
import { OrderFocusService } from '../../../application/orders/order-focus.service';
import { OrderOverviewStore } from '../../../application/orders/order-overview.store';
import { ShellSignalService } from '../../../application/shell/shell-signal.service';
import { OrderSummary } from '../../../domain/models/orders/order-summary.interface';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { NewOrderStubComponent } from '../../../testing/new-order-stub.testing';
import { NewOrderComponent } from '../../shared/new-order/new-order.component';
import { DraftsComponent } from './drafts.component';

const orderOf = (changes: Partial<OrderSummary> = {}): OrderSummary => ({
  id: 'o1',
  createdUtc: '2026-12-17T08:00:00Z',
  subject: 'Offerte Muster AG',
  verbatim: false,
  state: 'AwaitingAnswer',
  currentRound: 1,
  latestDraft: null,
  viaTool: null,
  excerpt: null,
  pendingQuestion: 'An wen geht die Offerte?',
  ...changes,
});

const ready = orderOf({
  id: 'o2',
  subject: 'Zusage',
  state: 'Open',
  pendingQuestion: null,
  latestDraft: { id: 'd2', round: 1, state: 'AwaitingRelease', createdUtc: '2026-12-17T08:00:00Z', templateKey: 'letter', format: 'Docx', previewAvailable: true },
});

describe('DraftsComponent', () => {
  const orders = signal<OrderSummary[] | null>(null);
  const ordersErrorKey = signal<string | null>(null);
  let hosted: boolean;

  const render = (list: OrderSummary[] | null): HTMLElement => {
    orders.set(list);
    TestBed.configureTestingModule({
      imports: [DraftsComponent],
      providers: [
        provideRouter([]),
        englishTranslation(),
        { provide: OrderOverviewStore, useValue: { orders, ordersErrorKey } },
        { provide: ShellSignalService, useValue: { inShellWindow: () => hosted } },
        { provide: LanguageService, useValue: { language: signal('en') } },
      ],
    }).overrideComponent(DraftsComponent, { remove: { imports: [NewOrderComponent] }, add: { imports: [NewOrderStubComponent] } });
    useEnglish();
    const fixture = TestBed.createComponent(DraftsComponent);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  };
  const cards = (host: HTMLElement): Element[] => [...host.querySelectorAll('kc-note-card')];
  const link = (card: Element): string | null | undefined => card.querySelector('a.note-open')?.getAttribute('href');

  beforeEach(() => (hosted = false));
  afterEach(() => TestBed.resetTestingModule());

  it('drops the binding of the bar to an opened order when the drafts are shown', () => {
    const release = vi.fn();
    TestBed.overrideProvider(OrderFocusService, { useValue: { release } });

    render([]);

    expect(release).toHaveBeenCalledOnce();
  });

  it('marks an order an external AI tool created with the label and the end of its key', () => {
    const host = render([orderOf({ viaTool: { label: 'Claude Code', displaySuffix: 'abcd' } }), orderOf({ id: 'o2', subject: 'Brief' })]);

    expect(cards(host)).toHaveLength(2);
    expect(cards(host)[0].querySelector('app-via-tool-badge')?.textContent?.trim()).toBe('via Claude Code (…abcd)');
    expect(cards(host)[1].querySelector('app-via-tool-badge')).toBeNull();
  });

  it('builds a card with title, labels, text and what there is to do', () => {
    const [card] = cards(render([ready]));

    expect(card.querySelector('.note-title')?.textContent?.trim()).toBe('Zusage');
    expect(card.querySelector('kc-icon-notes')).not.toBeNull();
    expect([...card.querySelectorAll('.chip')].map((chip) => chip.textContent?.trim())).toEqual(['awaiting release', 'Letter']);
    expect(card.querySelector('.chip-attention')?.textContent?.trim()).toBe('awaiting release');
    expect(card.querySelector('.note-todo-label')?.textContent?.trim()).toBe('What to do');
    expect(card.querySelector('.note-todo')?.textContent).toContain('Read and release.');
  });

  it('shows the excerpt of the draft', () => {
    const [card] = cards(render([{ ...ready, excerpt: 'Sehr geehrte Frau Beispiel' }]));

    expect(card.textContent).toContain('Sehr geehrte Frau Beispiel');
  });

  it('keeps an open question reachable in the conversation and opens a draft in its card', () => {
    const [question, draft] = cards(render([orderOf(), ready]));

    expect(question.textContent).toContain('An wen geht die Offerte?');
    expect(link(question)).toBe('/w?order=o1');
    expect(link(draft)).toBe('/orders/o2');
  });

  it('leaves released orders to the filed page', () => {
    const host = render([orderOf({ state: 'Released' })]);

    expect(cards(host)).toHaveLength(0);
    expect(host.textContent).toContain('No orders yet.');
  });

  it('keeps one simple input in a plain browser and none in the client, where the bar is the input', () => {
    expect(render([]).querySelector('app-new-order')).not.toBeNull();
    TestBed.resetTestingModule();
    hosted = true;

    expect(render([]).querySelector('app-new-order')).toBeNull();
  });
});
