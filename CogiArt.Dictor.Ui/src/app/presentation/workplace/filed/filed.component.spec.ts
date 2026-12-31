// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { LanguageService } from '@cogiart/common/language';
import { FilingsService } from '../../../application/filings/filings.service';
import { ListQueryStore } from '../../../application/orders/list-query.store';
import { OrderOverviewStore } from '../../../application/orders/order-overview.store';
import { Filing } from '../../../domain/models/orders/filing.interface';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { FiledComponent } from './filed.component';

const filing = (changes: Partial<Filing> = {}): Filing => ({
  id: 'f1',
  draftId: 'd1',
  orderId: 'o1',
  subject: 'Zusage Muster AG',
  fileName: 'zusage.docx',
  sha256: 'abcdef0123456789',
  sizeBytes: 10,
  filedUtc: '2026-12-17T08:00:00Z',
  templateKey: 'letter',
  format: 'Docx',
  excerpt: 'Sehr geehrte Frau Beispiel',
  ...changes,
});

describe('FiledComponent', () => {
  const filings = signal<Filing[] | null>(null);

  const render = (list: Filing[]) => {
    filings.set(list);
    TestBed.configureTestingModule({
      imports: [FiledComponent],
      providers: [
        englishTranslation(),
        { provide: OrderOverviewStore, useValue: { filings, filingsErrorKey: signal(null) } },
        { provide: FilingsService, useValue: { download: vi.fn() } },
        { provide: LanguageService, useValue: { language: signal('en') } },
      ],
    });
    useEnglish();
    const fixture = TestBed.createComponent(FiledComponent);
    fixture.detectChanges();
    return fixture;
  };
  const cards = (fixture: ReturnType<typeof render>): Element[] => [...(fixture.nativeElement as HTMLElement).querySelectorAll('kc-note-card')];

  afterEach(() => TestBed.resetTestingModule());

  it('builds a card with title, labels, text and what there is to do', () => {
    const [card] = cards(render([filing()]));

    expect(card.querySelector('.note-title')?.textContent?.trim()).toBe('Zusage Muster AG');
    expect(card.querySelector('kc-icon-tray')).not.toBeNull();
    expect([...card.querySelectorAll('.chip')].map((chip) => chip.textContent?.trim())).toEqual(['Letter', 'Filed as Word']);
    expect(card.textContent).toContain('Sehr geehrte Frau Beispiel');
    expect(card.querySelector('.note-todo')?.textContent).toContain('Nothing to do.');
  });

  it('names a filed letter whose title is only the opening mark of pasted text', () => {
    const [card] = cards(render([filing({ subject: '<<pasted-text 0123456789abcdef>>' })]));

    expect(card.querySelector('.note-title')?.textContent?.trim()).toBe('Pasted text');
  });

  it('keeps the checksum behind the details, not in the text of the card', () => {
    const [card] = cards(render([filing()]));

    expect(card.querySelector('details > summary')?.textContent?.trim()).toBe('Details');
    expect(card.querySelector('details .hash-text')).not.toBeNull();
    expect(card.querySelectorAll('.hash-text')).toHaveLength(1);
  });

  it('is searched by subject and text and filtered by kind', () => {
    const fixture = render([filing(), filing({ id: 'f2', subject: 'Offerte', templateKey: 'offer', excerpt: 'Drei Tage' })]);
    const query = TestBed.inject(ListQueryStore);

    query.term.set('drei tage');
    fixture.detectChanges();
    expect(cards(fixture)).toHaveLength(1);

    query.term.set('');
    query.filter.set('kind:letter');
    fixture.detectChanges();
    expect(cards(fixture).map((card) => card.querySelector('.note-title')?.textContent?.trim())).toEqual(['Zusage Muster AG']);
  });
});
