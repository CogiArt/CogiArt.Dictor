// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { LanguageService } from '@cogiart/common/language';
import { of } from 'rxjs';
import { OrdersService } from '../../../application/orders/orders.service';
import { OrderSummary } from '../../../domain/models/orders/order-summary.interface';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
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
  pendingQuestion: 'An wen geht die Offerte?',
  ...changes,
});

describe('DraftsComponent', () => {
  const orders = { list: vi.fn() };

  const render = (list: OrderSummary[]): HTMLElement => {
    orders.list.mockReturnValue(of(list));
    TestBed.configureTestingModule({
      imports: [DraftsComponent],
      providers: [
        provideRouter([]),
        englishTranslation(),
        { provide: OrdersService, useValue: orders },
        { provide: LanguageService, useValue: { language: signal('en') } },
      ],
    });
    useEnglish();
    const fixture = TestBed.createComponent(DraftsComponent);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  };

  afterEach(() => TestBed.resetTestingModule());

  it('marks an order an external AI tool created with the label and the end of its key', () => {
    const host = render([orderOf({ viaTool: { label: 'Claude Code', displaySuffix: 'abcd' } }), orderOf({ id: 'o2', subject: 'Brief' })]);

    const rows = [...host.querySelectorAll('kc-note-card')];
    expect(rows).toHaveLength(2);
    expect(rows[0].querySelector('app-via-tool-badge')?.textContent?.trim()).toBe('via Claude Code (…abcd)');
    expect(rows[1].querySelector('app-via-tool-badge')).toBeNull();
  });

  it('opens the draft card of an order from its note card', () => {
    const host = render([orderOf()]);

    const card = host.querySelector('kc-note-card')!;
    expect(card.querySelector('.note-title')?.textContent?.trim()).toBe('Offerte Muster AG');
    expect(card.querySelector('a.note-open')?.getAttribute('href')).toBe('/orders/o1');
  });
});
