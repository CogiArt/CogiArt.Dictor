// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { LanguageService } from '@cogiart/common/language';
import { Observable, of, throwError } from 'rxjs';

import { OrderFocusService } from '../../../application/orders/order-focus.service';
import { OrderOverviewStore } from '../../../application/orders/order-overview.store';
import { WritingModelService } from '../../../application/settings/writing-model.service';
import { Filing } from '../../../domain/models/orders/filing.interface';
import { OrderSummary } from '../../../domain/models/orders/order-summary.interface';
import { WritingModel } from '../../../domain/models/settings/writing-model.interface';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { OverviewComponent } from './overview.component';

const now = new Date().toISOString();
const draftOrder = (id: string, over: Partial<OrderSummary> = {}): OrderSummary => ({
  id,
  createdUtc: now,
  subject: `Letter ${id}`,
  verbatim: false,
  state: 'Open',
  currentRound: 1,
  latestDraft: { id: `d-${id}`, round: 1, state: 'AwaitingRelease', createdUtc: now, templateKey: 'letter', format: 'Docx', previewAvailable: true },
  viaTool: null,
  pendingQuestion: null,
  excerpt: null,
  ...over,
});

describe('OverviewComponent', () => {
  let fixture: ComponentFixture<OverviewComponent>;
  const orders = signal<OrderSummary[] | null>([]);
  const filings = signal<Filing[] | null>([]);
  const ordersErrorKey = signal<string | null>(null);
  const store = { orders, filings, ordersErrorKey, filingsErrorKey: signal<string | null>(null), refresh: vi.fn() };
  const focus = { release: vi.fn() };
  let model: () => Observable<WritingModel>;

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const numbers = (): (string | undefined)[] => [...element().querySelectorAll('.hero-number')].map((node) => node.textContent?.trim());
  const render = (): void => {
    TestBed.configureTestingModule({
      imports: [OverviewComponent],
      providers: [
        provideRouter([]),
        englishTranslation(),
        { provide: LanguageService, useValue: { language: signal('en') } },
        { provide: OrderOverviewStore, useValue: store },
        { provide: OrderFocusService, useValue: focus },
        { provide: WritingModelService, useValue: { read: () => model() } },
      ],
    });
    useEnglish();
    fixture = TestBed.createComponent(OverviewComponent);
    fixture.detectChanges();
  };

  beforeEach(() => {
    vi.clearAllMocks();
    orders.set([]);
    filings.set([]);
    ordersErrorKey.set(null);
    model = () => of({ configured: true, modelName: 'Example model', local: false });
  });

  afterEach(() => TestBed.resetTestingModule());

  it('shows the five figures: waiting, unfinished, questions, approved and the model', () => {
    orders.set([draftOrder('1'), draftOrder('2'), draftOrder('3', { state: 'AwaitingAnswer' })]);
    filings.set([{ filedUtc: now } as Filing]);
    render();

    expect(numbers()).toEqual(['2', '3', '1', '1', 'Ready']);
    expect(element().textContent).toContain('Example model');
    expect(element().querySelector('.overview-start')).toBeNull();
    expect(focus.release).toHaveBeenCalled();
  });

  it('reads everything again with the command beside the title', () => {
    const read = vi.fn(() => of({ configured: true, modelName: 'Example model', local: false }));
    model = read;
    render();

    const button = element().querySelector<HTMLButtonElement>('kc-overview-head button')!;
    button.click();

    expect(button.getAttribute('aria-label')).toBe('Load again');
    expect(store.refresh).toHaveBeenCalledTimes(1);
    expect(read).toHaveBeenCalledTimes(2);
  });

  it('leads from a listed draft to the draft', () => {
    orders.set([draftOrder('abc')]);
    render();

    expect(element().querySelector('kc-overview-list a')?.getAttribute('href')).toBe('/orders/abc');
  });

  it('names a listed order whose title is only the opening mark of pasted text', () => {
    orders.set([draftOrder('abc', { subject: '<<pasted-text 0123456789abcdef>>' })]);
    render();

    expect(element().querySelector('kc-overview-list')!.textContent).not.toContain('pasted-text');
    expect(element().querySelector('kc-overview-list')!.textContent).toContain('Pasted text');
  });

  it('shows the chart of the writing jobs', () => {
    orders.set([draftOrder('1')]);
    render();

    expect(element().querySelectorAll('kc-day-bar-chart tbody tr')).toHaveLength(14);
  });

  it('names the AI access as the next step while no model is set up and nothing exists yet', () => {
    model = () => of({ configured: false, modelName: null, local: false });
    render();

    expect(numbers()[4]).toBe('Missing');
    const link = element().querySelector('.overview-start a');
    expect(link?.getAttribute('href')).toBe('/settings#settings-ai');
  });

  it('names the first order as the next step when the model is ready', () => {
    render();

    expect(element().querySelector('.overview-start a')?.getAttribute('href')).toBe('/drafts');
  });

  it('says on the card that the model could not be read, not that it is missing', () => {
    model = () => throwError(() => new Error('down'));
    render();

    expect(numbers()).not.toContain('Missing');
    expect(element().querySelector('.tile-error')).not.toBeNull();
  });

  it('shows a failed load of the orders on its cards and loads again on retry', () => {
    orders.set(null);
    ordersErrorKey.set('errors.unreachable');
    render();

    element().querySelector<HTMLButtonElement>('.tile-error button')!.click();

    expect(store.refresh).toHaveBeenCalled();
    expect(element().querySelector('.overview-start')).toBeNull();
  });
});
