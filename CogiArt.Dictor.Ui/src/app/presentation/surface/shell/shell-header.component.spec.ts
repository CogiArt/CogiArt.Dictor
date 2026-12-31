// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Search, filter and bell of the frame, driven through the shell with real stores.
 */
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { KcSectionJumpService } from '@cogiart/common/frame';
import { ListQueryStore } from '../../../application/orders/list-query.store';
import { OrderOverviewStore } from '../../../application/orders/order-overview.store';
import { SessionService } from '../../../application/session/session.service';
import { OrderSummary } from '../../../domain/models/orders/order-summary.interface';
import { speechTesting } from '../../../testing/speech.testing';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { ToastService } from '../../toast/toast.service';
import { ShellComponent } from './shell.component';
import { Component } from '@angular/core';

@Component({ selector: 'app-blank', template: '' })
class BlankComponent {}

const order = (changes: Partial<OrderSummary>): OrderSummary => ({
  id: 'o1',
  createdUtc: '2026-12-17T08:00:00Z',
  subject: 'Offerte Muster AG',
  verbatim: false,
  state: 'AwaitingAnswer',
  currentRound: 1,
  latestDraft: null,
  viaTool: null,
  excerpt: null,
  pendingQuestion: 'An wen?',
  ...changes,
});
const ready = order({
  id: 'o2',
  subject: 'Zusage',
  state: 'Open',
  pendingQuestion: null,
  latestDraft: { id: 'd2', round: 1, state: 'AwaitingRelease', createdUtc: '', templateKey: 'letter', format: 'Docx', previewAvailable: true },
});

describe('ShellComponent header', () => {
  let fixture: ComponentFixture<ShellComponent>;
  const orders = signal<OrderSummary[] | null>(null);
  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const query = <T extends HTMLElement = HTMLElement>(selector: string): T | null => element().querySelector<T>(selector);
  const options = (): string[] => [...element().querySelectorAll('.kc-frame-filter option')].map((option) => option.textContent!.trim());
  const go = async (url: string): Promise<void> => {
    await TestBed.inject(Router).navigateByUrl(url);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  beforeEach(async () => {
    orders.set([order({}), ready, order({ id: 'o3', state: 'Released' })]);
    TestBed.configureTestingModule({
      imports: [ShellComponent],
      providers: [
        provideRouter(['overview', 'drafts', 'filed', 'w', 'settings', 'profile', 'orders/:id'].map((path) => ({ path, component: BlankComponent }))),
        englishTranslation(),
        speechTesting(),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: SessionService, useValue: { state: signal('SignedIn'), checkFailed: signal(false), signInAtHouse: signal(false), serverMode: signal(false), refresh: () => of('SignedIn') } },
        { provide: ToastService, useValue: {} },
        { provide: KcSectionJumpService, useValue: { start: vi.fn() } },
        { provide: OrderOverviewStore, useValue: { orders, ordersErrorKey: signal(null), filings: signal([]), refresh: vi.fn() } },
      ],
    });
    useEnglish();
    fixture = TestBed.createComponent(ShellComponent);
    await go('/drafts');
  });

  afterEach(() => TestBed.resetTestingModule());

  it('searches the drafts, and the filed letters on their page, starting empty there', async () => {
    const field = query<HTMLInputElement>('.kc-frame-search input')!;
    expect(field.placeholder).toBe('Search drafts');
    field.value = 'zusage';
    field.dispatchEvent(new Event('input'));
    expect(TestBed.inject(ListQueryStore).term()).toBe('zusage');

    await go('/filed');

    expect(TestBed.inject(ListQueryStore).term()).toBe('');
    expect(query<HTMLInputElement>('.kc-frame-search input')!.placeholder).toBe('Search filed letters');
  });

  it('offers only the states and kinds that the drafts have', () => {
    expect(options()).toEqual(['All drafts', 'waiting for your answer', 'awaiting release', 'Letter']);
  });

  it('falls back to all when the chosen state is gone', () => {
    const list = TestBed.inject(ListQueryStore);
    list.filter.set('state:release');
    fixture.detectChanges();

    orders.set([order({})]);
    fixture.detectChanges();

    expect(list.filter()).toBe('');
  });

  it('leads to the drafts when Enter is pressed on another page', async () => {
    await go('/w');
    const field = query<HTMLInputElement>('.kc-frame-search input')!;
    field.value = 'zusage';
    field.dispatchEvent(new Event('input'));

    field.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
    await fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/drafts');
    expect(TestBed.inject(ListQueryStore).term()).toBe('zusage');
  });

  it('counts the open question and the draft waiting for release in the bell and links to them', () => {
    expect(query('.kc-frame-badge')?.textContent?.trim()).toBe('2');
    query<HTMLButtonElement>('.kc-frame-bell')!.click();
    fixture.detectChanges();

    const links = [...element().querySelectorAll('.bell-list a')];
    expect(links.map((link) => link.getAttribute('href'))).toEqual(['/w?order=o1', '/orders/o2']);
    expect(links[0].textContent).toContain('Question open');
    expect(links[1].textContent).toContain('Ready to release');
  });

  it('names a bell entry whose title is only the opening mark of pasted text', () => {
    orders.set([order({ subject: '<<pasted-text 0123456789abcdef>>' })]);
    fixture.detectChanges();
    query<HTMLButtonElement>('.kc-frame-bell')!.click();
    fixture.detectChanges();

    const list = query('.bell-list')!.textContent;
    expect(list).not.toContain('pasted-text');
    expect(list).toContain('Pasted text');
  });

  it('says quietly that nothing is open', () => {
    orders.set([]);
    fixture.detectChanges();
    expect(query('.kc-frame-badge')).toBeNull();

    query<HTMLButtonElement>('.kc-frame-bell')!.click();
    fixture.detectChanges();

    expect(query('.bell-empty')?.textContent?.trim()).toBe('Nothing open.');
  });

  it('keeps the place of search and filter on the overview, in settings and profile, invisible', async () => {
    for (const url of ['/overview', '/settings', '/profile']) {
      await go(url);
      expect(query('.kc-frame-search')?.classList).toContain('kc-frame-concealed');
      expect(query('.kc-frame-filter')?.classList).toContain('kc-frame-concealed');
      expect(query('.kc-frame-bell')).not.toBeNull();
    }
  });
});
