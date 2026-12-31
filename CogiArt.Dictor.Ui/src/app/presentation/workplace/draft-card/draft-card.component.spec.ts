// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TranslateService } from '@ngx-translate/core';
import { provideRouter } from '@angular/router';
import { EMPTY, Subject, of, throwError } from 'rxjs';
import { DraftPreviewService } from '../../../application/drafts/draft-preview.service';
import { DraftsService } from '../../../application/drafts/drafts.service';
import { OrderFocusService } from '../../../application/orders/order-focus.service';
import { OrderOverviewStore } from '../../../application/orders/order-overview.store';
import { KcElsewhereService } from '@cogiart/common/frame';
import { OrderPostingService } from '../../../application/orders/order-posting.service';
import { OrdersService } from '../../../application/orders/orders.service';
import { Draft } from '../../../domain/models/orders/draft.interface';
import { OrderDetail } from '../../../domain/models/orders/order-detail.interface';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { ToastService } from '../../toast/toast.service';
import { DraftCardComponent } from './draft-card.component';

const SHA = 'abcdef0123456789abcdef0123456789abcdef0123456789abcdef0123456789';

const draftOf = (changes: Partial<Draft> = {}): Draft => ({
  id: 'd1',
  orderId: 'o1',
  round: 1,
  state: 'AwaitingRelease',
  createdUtc: '2026-12-16T22:57:07.123Z',
  composedBy: 'Verbatim',
  templateKey: 'letter',
  format: 'Docx',
  subject: 'Kündigung',
  fields: { subject: 'Kündigung' },
  body: '# Kündigung\n\nHiermit kündige ich.',
  sha256: SHA,
  sizeBytes: 6543,
  previewAvailable: true,
  filingId: null,
  placeholders: [],
  insertedValues: false,
  ...changes,
});

const orderOf = (changes: Partial<OrderDetail> = {}): OrderDetail => ({
  id: 'o1',
  createdUtc: '2026-12-16T22:57:07.123Z',
  templateKey: 'letter',
  subject: 'Kündigung',
  verbatim: true,
  state: 'Open',
  currentRound: 1,
  messages: [],
  drafts: [
    {
      id: 'd1',
      round: 1,
      state: 'AwaitingRelease',
      createdUtc: '2026-12-16T22:57:07.123Z',
      templateKey: 'letter',
      format: 'Docx',
      previewAvailable: true,
    },
  ],
  ...changes,
});

describe('DraftCardComponent', () => {
  let fixture: ComponentFixture<DraftCardComponent>;
  let draft: Draft;
  let order: OrderDetail;
  const orders = { get: vi.fn(), revise: vi.fn() };
  const drafts = { get: vi.fn(), releaseAndDownload: vi.fn(), discard: vi.fn(), downloadFiling: vi.fn(), fillPlaceholders: vi.fn() };
  const renderPage = vi.fn().mockResolvedValue(undefined);
  const destroy = vi.fn();
  const preview = { open: vi.fn() };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const query = (selector: string): HTMLElement | null => element().querySelector(selector);

  const create = async (): Promise<void> => {
    orders.get.mockImplementation(() => of(order));
    drafts.get.mockImplementation(() => of(draft));
    fixture = TestBed.createComponent(DraftCardComponent);
    fixture.componentRef.setInput('id', 'o1');
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  beforeEach(() => {
    draft = draftOf();
    order = orderOf();
    vi.clearAllMocks();
    preview.open.mockResolvedValue({ pageCount: 2, renderPage, destroy });
    TestBed.configureTestingModule({
      imports: [DraftCardComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        englishTranslation(),
        { provide: OrdersService, useValue: orders },
        { provide: DraftsService, useValue: drafts },
        { provide: DraftPreviewService, useValue: preview },
      ],
    });
    useEnglish();
  });

  afterEach(() => TestBed.resetTestingModule());

  describe('when the address changes to another order', () => {
    const orderB = (): OrderDetail => orderOf({ id: 'o2' });

    const switchTo = async (id: string): Promise<void> => {
      fixture.componentRef.setInput('id', id);
      fixture.detectChanges();
      await fixture.whenStable();
      fixture.detectChanges();
    };

    it('drops a begun revision, so nothing of it can be sent to the other order', async () => {
      await create();
      fixture.componentInstance.startRevision();
      fixture.componentInstance.revisionText.set('A new text for the first letter.');
      fixture.detectChanges();
      order = orderB();

      await switchTo('o2');
      fixture.componentInstance.sendRevision(new Event('submit'));

      expect(query('#draft-revision')).toBeNull();
      expect(fixture.componentInstance.revisionText()).toBe('');
      expect(orders.revise).not.toHaveBeenCalled();
    });

    it('drops an open question before discarding', async () => {
      await create();
      fixture.componentInstance.askDiscard();
      fixture.detectChanges();
      order = orderB();

      await switchTo('o2');

      expect(query('#draft-discard-question')).toBeNull();
      expect(query('#draft-discard')).not.toBeNull();
    });

    it('keeps nothing of the first order on screen while the other one is still loading', async () => {
      await create();
      orders.get.mockImplementation(() => new Subject<OrderDetail>());

      await switchTo('o2');

      expect(fixture.componentInstance.order()).toBeNull();
      expect(fixture.componentInstance.draft()).toBeNull();
      expect(query('#draft-hash')).toBeNull();
    });

    it('ignores a late answer about the first order', async () => {
      const late = new Subject<OrderDetail>();
      await create();
      orders.get.mockImplementation((id: string) => (id === 'o1' ? late : of(orderB())));
      fixture.componentRef.setInput('revision', 1);
      fixture.detectChanges();
      await switchTo('o2');

      late.next(orderOf());
      fixture.detectChanges();

      expect(fixture.componentInstance.order()?.id).toBe('o2');
    });

    it('does not show the failure of an action on the first order under the other one', async () => {
      const alarm = vi.spyOn(TestBed.inject(ToastService), 'showError');
      const release = new Subject<void>();
      drafts.releaseAndDownload.mockReturnValue(release);
      await create();
      fixture.componentInstance.release();
      order = orderB();
      await switchTo('o2');

      release.error(new HttpErrorResponse({ status: 500 }));
      fixture.detectChanges();

      expect(fixture.componentInstance.errorKey()).toBeNull();
      expect(fixture.componentInstance.busy()).toBe(false);
      expect(alarm).toHaveBeenCalledOnce();
    });
  });

  it.each([
    [true, '#draft-compact-title'],
    [false, '.draft-title, kc-page-title .page-title'],
  ])('names a draft whose title is only the opening mark of pasted text, compact %s', async (compact, selector) => {
    draft = draftOf({ subject: '<<pasted-text 0123456789abcdef>>' });
    orders.get.mockImplementation(() => of(order));
    drafts.get.mockImplementation(() => of(draft));
    fixture = TestBed.createComponent(DraftCardComponent);
    fixture.componentRef.setInput('id', 'o1');
    fixture.componentRef.setInput('compact', compact);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(query(selector)?.textContent?.trim()).toBe('Pasted text');
  });

  it('shows the open question on the order page at once, with and without a draft', async () => {
    const asked = { state: 'AwaitingAnswer', messages: [{ author: 'Dictor', text: 'To whom is the letter?' }] } as never as Partial<OrderDetail>;
    order = orderOf({ ...asked, drafts: [] });
    await create();
    expect(query('#draft-question')?.textContent).toContain('To whom is the letter?');

    order = orderOf(asked);
    fixture.componentRef.setInput('revision', 1);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(query('#draft-question')?.textContent).toContain('To whom is the letter?');

    fixture.componentRef.setInput('embedded', true);
    fixture.detectChanges();
    expect(query('#draft-question')).toBeNull();
  });

  describe('typed placeholder values', () => {
    const input = (index = 0): HTMLInputElement => element().querySelectorAll<HTMLInputElement>('#placeholder-fill input')[index];

    const type = (index: number, value: string): void => {
      input(index).value = value;
      input(index).dispatchEvent(new Event('input'));
      fixture.detectChanges();
    };

    const render = async (): Promise<void> => {
      fixture.detectChanges();
      await fixture.whenStable();
      fixture.detectChanges();
    };

    /** The card inside a frame, where it reads the order again when the list of the server shows a new turn. */
    const createInFrame = async (): Promise<(currentRound: number) => Promise<void>> => {
      Object.defineProperty(TestBed.inject(KcElsewhereService), 'inFrame', { value: true });
      await create();
      const list = TestBed.inject(OrderOverviewStore);
      const listed = async (currentRound: number) => {
        list.orders.set([{ id: 'o1', state: 'Open', currentRound, latestDraft: null, pendingQuestion: null } as never]);
        await render();
      };
      await listed(1);
      return listed;
    };

    it('stay while the same draft is read again, for the placeholders it still has', async () => {
      draft = draftOf({ placeholders: ['NAME-0001', 'NAME-0002'] });
      const listed = await createInFrame();
      type(0, 'Kim');
      type(1, 'Robin');
      draft = draftOf({ placeholders: ['NAME-0001', 'NAME-0003'] });

      await listed(2);

      expect([input(0).value, input(1).value]).toEqual(['Kim', '']);
    });

    it('are gone for a new draft, also under the same name, and the card says why', async () => {
      draft = draftOf({ placeholders: ['NAME-0001'] });
      const listed = await createInFrame();
      type(0, 'Kim');
      draft = draftOf({ id: 'd2', round: 2, placeholders: ['NAME-0001'] });

      await listed(2);

      expect(input().value).toBe('');
      expect(query('#placeholder-values-dropped')).not.toBeNull();
    });

    it('are not there for another order with the same placeholder', async () => {
      draft = draftOf({ placeholders: ['NAME-0001'] });
      await create();
      type(0, 'Kim');
      order = orderOf({ id: 'o2' });
      draft = draftOf({ id: 'd9', orderId: 'o2', placeholders: ['NAME-0001'] });

      fixture.componentRef.setInput('id', 'o2');
      await render();

      expect(input().value).toBe('');
    });
  });

  it('says that an unknown or deleted order does not exist and leads back to the drafts', async () => {
    orders.get.mockImplementation(() => throwError(() => new HttpErrorResponse({ status: 404 })));
    fixture = TestBed.createComponent(DraftCardComponent);
    fixture.componentRef.setInput('id', 'o1');
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(query('#order-missing')?.textContent).toContain('This order does not exist.');
    expect(query('#order-missing-back')?.getAttribute('href')).toBe('/drafts');
  });

  it('reads its order again inside a frame when the list of the server shows a new turn, and only then', async () => {
    Object.defineProperty(TestBed.inject(KcElsewhereService), 'inFrame', { value: true });
    await create();
    const list = TestBed.inject(OrderOverviewStore);
    const listed = (currentRound: number) => {
      list.orders.set([{ id: 'o1', state: 'Open', currentRound, latestDraft: null, pendingQuestion: null } as never]);
      fixture.detectChanges();
    };

    listed(1);
    listed(1);
    expect(orders.get).toHaveBeenCalledTimes(1);
    listed(2);
    expect(orders.get).toHaveBeenCalledTimes(2);
    fixture.componentInstance.startRevision();
    listed(3);
    expect(orders.get).toHaveBeenCalledTimes(2);
  });

  it('shows the new turn another window sent for its order, but not over a revision being written', async () => {
    const touched = new Subject<string>();
    Object.defineProperty(TestBed.inject(OrderPostingService), 'touchedElsewhere', { value: touched });
    await create();

    touched.next('o2');
    expect(orders.get).toHaveBeenCalledTimes(1);
    touched.next('o1');
    expect(orders.get).toHaveBeenCalledTimes(2);
    fixture.componentInstance.startRevision();
    touched.next('o1');

    expect(orders.get).toHaveBeenCalledTimes(2);
  });

  it('reports an order opened on its own page to the bar, and not when it is embedded in the conversation', async () => {
    const focus = vi.spyOn(TestBed.inject(OrderFocusService), 'focus');
    await create();
    const embedded = TestBed.createComponent(DraftCardComponent);
    embedded.componentRef.setInput('id', 'o9');
    embedded.componentRef.setInput('embedded', true);
    embedded.detectChanges();

    expect(focus).toHaveBeenCalledExactlyOnceWith('o1');
  });

  it('shows the first twelve hex characters of the hash, the note that the preview is not Word and one canvas per page', async () => {
    await create();

    expect(query('#draft-hash')?.textContent?.trim()).toBe('abcdef012345');
    expect(query('#draft-hash')?.getAttribute('title')).toBe(SHA);
    expect(query('#draft-preview-note')?.textContent).toContain('not Word');
    expect(preview.open).toHaveBeenCalledWith('d1');
    expect(element().querySelectorAll('canvas.page-canvas')).toHaveLength(2);
    expect(renderPage).toHaveBeenCalledTimes(2);
    expect(renderPage.mock.calls.map((call) => call[0])).toEqual([1, 2]);
  });

  it('folds round, author and checksum under Details and keeps the state and the plain release sentence in view', async () => {
    await create();

    const more = query('#draft-more') as HTMLDetailsElement;
    expect(more.open).toBe(false);
    expect(more.querySelector('summary')?.textContent?.trim()).toBe('Details');
    expect(more.querySelector('#draft-hash')).not.toBeNull();
    expect(more.querySelector('#draft-round')).not.toBeNull();
    expect(more.querySelector('#draft-composed-by')).not.toBeNull();
    expect(more.querySelector('#draft-state')).toBeNull();
    expect(query('#draft-state')).not.toBeNull();
    expect(query('#draft-release-hint')?.textContent).toContain('exactly the file shown here');
    expect(query('#draft-release-hint')?.textContent).toContain('sends nothing');
    expect(query('#draft-release')?.getAttribute('aria-label')).not.toContain('abcdef');
  });

  it('releases the shown draft (with its hash) through the release command and reloads the order', async () => {
    drafts.releaseAndDownload.mockReturnValue(of({ id: 'f1' }));
    await create();

    query('#draft-release')?.click();

    expect(drafts.releaseAndDownload).toHaveBeenCalledWith(draft);
    expect(orders.get).toHaveBeenCalledTimes(2);
  });

  it('shows the order as it is when the release did not come about', async () => {
    drafts.releaseAndDownload.mockReturnValue(EMPTY);
    const showSuccess = vi.spyOn(TestBed.inject(ToastService), 'showSuccess');
    await create();

    query('#draft-release')?.click();

    expect(orders.get).toHaveBeenCalledTimes(2);
    expect(showSuccess).not.toHaveBeenCalled();
  });

  it('says "no preview" when the draft has none, opens no preview and still offers the release', async () => {
    draft = draftOf({ previewAvailable: false });
    await create();

    expect(query('#draft-no-preview')).not.toBeNull();
    expect(preview.open).not.toHaveBeenCalled();
    expect(query('#draft-release')).not.toBeNull();
  });

  it('lets no held Enter discard', async () => {
    await create();
    const held = (selector: string): boolean => {
      const event = new KeyboardEvent('keydown', { key: 'Enter', repeat: true, bubbles: true, cancelable: true });
      query(selector)!.dispatchEvent(event);
      return event.defaultPrevented;
    };

    expect(held('#draft-discard')).toBe(true);
    query('#draft-discard')!.click();
    fixture.detectChanges();
    expect(held('#draft-discard-confirm')).toBe(true);
  });

  it('asks in the page before it discards', async () => {
    drafts.discard.mockReturnValue(of(draftOf({ state: 'Discarded' })));
    await create();

    query('#draft-discard')?.click();
    fixture.detectChanges();
    expect(drafts.discard).not.toHaveBeenCalled();
    expect(query('#draft-discard-question')).not.toBeNull();

    query('#draft-discard-confirm')?.click();
    expect(drafts.discard).toHaveBeenCalledWith('d1');
  });

  it('hands a revision to the window when embedded and takes it itself when the window has no input', async () => {
    await create();
    const asked: string[] = [];
    fixture.componentInstance.reviseRequested.subscribe((body) => asked.push(body));
    fixture.componentRef.setInput('embedded', true);
    fixture.detectChanges();

    query('#draft-revise')?.click();
    fixture.detectChanges();
    expect(asked).toEqual([draft.body]);
    expect(query('#draft-revision')).toBeNull();

    fixture.componentRef.setInput('inlineRevise', true);
    query('#draft-revise')?.click();
    fixture.detectChanges();

    expect(asked).toHaveLength(1);
    expect(query('#draft-revision')).not.toBeNull();
  });

  it('prefills a revision of a verbatim order with the body and sends it as a new round', async () => {
    orders.revise.mockReturnValue(of({ orderId: 'o1', state: 'Open', round: 2, question: null, draft: draftOf({ id: 'd2', round: 2 }) }));
    await create();

    query('#draft-revise')?.click();
    fixture.detectChanges();
    expect(fixture.componentInstance.revisionText()).toBe(draft.body);

    fixture.componentInstance.revisionText.set('Neuer Text');
    query('#draft-revision-send')?.click();
    expect(orders.revise).toHaveBeenCalledWith('o1', 'Neuer Text', false);
  });

  it('asks once before a model order with inserted values is revised and sends the consent', async () => {
    order = orderOf({ verbatim: false });
    draft = draftOf({ insertedValues: true });
    orders.revise.mockReturnValue(of({ orderId: 'o1', state: 'Open', round: 2, question: null, draft: draftOf({ id: 'd2', round: 2 }) }));
    await create();

    query('#draft-revise')?.click();
    fixture.detectChanges();
    expect(query('#inserted-values-question')?.textContent).toContain('go to the AI model');
    expect(query('#draft-revision')).toBeNull();

    query('#inserted-values-confirm')?.click();
    fixture.detectChanges();
    fixture.componentInstance.revisionText.set('Kürzer');
    query('#draft-revision-send')?.click();

    expect(orders.revise).toHaveBeenCalledWith('o1', 'Kürzer', true);
  });

  it('does not ask for a verbatim order with inserted values, because nothing goes to a model', async () => {
    draft = draftOf({ insertedValues: true });
    await create();

    query('#draft-revise')?.click();
    fixture.detectChanges();

    expect(query('#inserted-values-question')).toBeNull();
    expect(query('#draft-revision')).not.toBeNull();
  });

  it('drops the revision when the question about inserted values is cancelled', async () => {
    order = orderOf({ verbatim: false });
    draft = draftOf({ insertedValues: true });
    await create();

    query('#draft-revise')?.click();
    fixture.detectChanges();
    query('#inserted-values-cancel')?.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.mode()).toBe('view');
    expect(orders.revise).not.toHaveBeenCalled();
  });

  it('asks when the server wants the consent and keeps the typed text', async () => {
    order = orderOf({ verbatim: false });
    orders.revise.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'insertedValuesConfirm' } })));
    await create();
    query('#draft-revise')?.click();
    fixture.detectChanges();
    fixture.componentInstance.revisionText.set('Kürzer');

    query('#draft-revision-send')?.click();
    fixture.detectChanges();

    expect(query('#inserted-values-question')).not.toBeNull();
    expect(query('#draft-error')?.textContent?.trim()).toBe('');
    query('#inserted-values-confirm')?.click();
    fixture.detectChanges();
    expect(fixture.componentInstance.revisionText()).toBe('Kürzer');
    expect(fixture.componentInstance.revisionConsent()).toBe(true);
  });

  it('starts an empty change request for a model order', async () => {
    order = orderOf({ verbatim: false });
    await create();

    query('#draft-revise')?.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.revisionText()).toBe('');
    expect(query('label[for="draft-revision"]')?.textContent).toContain('model');
  });

  it('shows the format chip and the server total of an offer', async () => {
    draft = draftOf({
      composedBy: 'Model',
      templateKey: 'offer',
      fields: { subject: 'Offerte', currency: 'CHF', total: 3600, language: 'en' },
    });
    await create();

    expect(query('#draft-format')?.textContent).toContain('Offer');
    expect(query('#draft-format')?.textContent).toContain('Word');
    expect(query('#draft-total')?.textContent?.trim()).toBe('CHF 3,600.00');
  });

  it('shows the total as the server printed it in the document', async () => {
    draft = draftOf({
      composedBy: 'Model',
      templateKey: 'offer',
      fields: { subject: 'Offre', currency: 'CHF', total: 3600, totalText: "3'600.00", language: 'fr' },
    });
    await create();

    expect(query('#draft-total')?.textContent?.trim()).toBe("CHF 3'600.00");
  });

  it('notes in the UI language that the draft is English because the recipient language is not offered', async () => {
    draft = draftOf({
      composedBy: 'Model',
      templateKey: 'letter',
      fields: { subject: 'Offer', language: 'en', languageFallback: 'es' },
    });
    await create();

    expect(query('#draft-language-fallback')?.textContent?.trim()).toBe('English, because Dictor does not offer Spanish');

    TestBed.inject(TranslateService).use('de');
    fixture.detectChanges();
    expect(query('#draft-language-fallback')?.textContent?.trim()).toBe('Englisch, weil Dictor Spanisch nicht anbietet');
  });

  it('shows no language note when the language was offered', async () => {
    draft = draftOf({ composedBy: 'Model', templateKey: 'letter', fields: { subject: 'Brief', language: 'de' } });
    await create();

    expect(query('#draft-language-fallback')).toBeNull();
    expect(query('#draft-language-mismatch')).toBeNull();
  });

  it('notes in the UI language which language the rule expected when the draft kept another', async () => {
    draft = draftOf({
      composedBy: 'Model',
      templateKey: 'letter',
      fields: { subject: 'Kündigung', language: 'de', languageExpected: 'en' },
    });
    await create();

    expect(query('#draft-language-mismatch')?.textContent?.trim()).toBe('German, although the language rule expected English');
    expect(query('#draft-language-fallback')).toBeNull();

    TestBed.inject(TranslateService).use('de');
    fixture.detectChanges();
    expect(query('#draft-language-mismatch')?.textContent?.trim()).toBe('Deutsch, obwohl die Sprachregel Englisch verlangte');
  });

  it('shows no total for a note, even when the server sends one', async () => {
    draft = draftOf({
      composedBy: 'Model',
      templateKey: 'note',
      fields: { subject: 'Notiz', currency: 'CHF', total: 0, language: 'en' },
    });
    await create();

    expect(query('#draft-total')).toBeNull();
  });

  it('shows no total for an offer whose total is null', async () => {
    draft = draftOf({
      composedBy: 'Model',
      templateKey: 'offer',
      fields: { subject: 'Offerte', total: null as unknown as number },
    });
    await create();

    expect(query('#draft-total')).toBeNull();
  });

  it('shows a Markdown draft as safe text blocks without a PDF preview', async () => {
    draft = draftOf({
      templateKey: 'markdown',
      format: 'Markdown',
      previewAvailable: false,
      body: '# Ticket\n\nSiehe [Link](https://example.com) <b>fett</b>',
    });
    await create();

    expect(query('#draft-format')?.textContent).toContain('E-mail or text');
    expect(query('#draft-format')?.textContent).toContain('Markdown');
    expect(preview.open).not.toHaveBeenCalled();
    expect(query('#draft-no-preview')).toBeNull();
    expect(query('#markdown-view a')).toBeNull();
    expect(query('#markdown-view b')).toBeNull();
    expect(query('#markdown-view')?.textContent).toContain('<b>fett</b>');

    query('#markdown-raw-toggle')?.click();
    fixture.detectChanges();
    expect(query('#markdown-raw')?.textContent).toBe(draft.body);
  });

  it('shows an Excel draft as a table with its sheet and row count and the PDF preview, without a total', async () => {
    draft = draftOf({
      composedBy: 'Model',
      templateKey: 'sheet',
      format: 'Xlsx',
      subject: 'Kostenaufstellung Sommerfest',
      body: '',
      fields: {
        title: 'Kostenaufstellung Sommerfest',
        total: 9,
        sheets: [
          { name: 'Kosten', columns: [{ header: 'Posten', type: 'text' }], rows: [['Miete'], ['Essen'], ['Getränke']] },
          { name: 'Notizen', columns: [{ header: 'Text', type: 'text' }], rows: [['x']] },
        ],
      },
    });
    await create();

    expect(query('#draft-format')?.textContent).toContain('Table');
    expect(query('#draft-format')?.textContent).toContain('Excel');
    expect(query('#draft-format svg')).not.toBeNull();
    expect(query('#draft-sheet-size')?.textContent?.trim()).toBe('Sheets: 2, rows: 4');
    expect(query('#draft-total')).toBeNull();
    expect(query('#draft-preview-note')?.textContent).toContain('not Excel');
    expect(preview.open).toHaveBeenCalled();
  });

  it('shows a PowerPoint draft with its slide count, the preview note and the outline with speaker notes as text', async () => {
    draft = draftOf({
      composedBy: 'Model',
      templateKey: 'slides',
      format: 'Pptx',
      subject: 'Ergebnisse Q4',
      body: '',
      fields: {
        title: 'Ergebnisse Q4',
        slides: [
          { layout: 'title', title: 'Ergebnisse Q4', subtitle: 'Team-Meeting', notes: 'Begrüssung.\nZiel nennen.' },
          {
            layout: 'bullets',
            title: '<b>Was gut lief</b>',
            bullets: [
              { text: 'Umsatz über Plan', level: 0 },
              { text: '+8 %', level: 1 },
            ],
          },
          {
            layout: 'twoColumn',
            title: 'Vorher und nachher',
            left: { heading: 'Vorher', bullets: [{ text: 'Manuell', level: 0 }] },
            right: { bullets: [{ text: 'Automatisch', level: 0 }] },
          },
          { layout: 'table', title: 'Kennzahlen', columns: ['Monat', 'Umsatz'], rows: [['Oktober', null]] },
        ],
      },
    });
    await create();

    expect(query('#draft-format')?.textContent).toContain('Presentation');
    expect(query('#draft-format')?.textContent).toContain('PowerPoint');
    expect(query('#draft-format svg')).not.toBeNull();
    expect(query('#draft-slide-count')?.textContent?.trim()).toBe('Slides: 4');
    expect(query('#draft-sheet-size')).toBeNull();
    expect(query('#draft-preview-note')?.textContent).toContain('not PowerPoint');
    expect(preview.open).toHaveBeenCalled();
    const outline = query('#slide-outline');
    expect(outline?.querySelectorAll(':scope > li').length).toBe(4);
    expect(outline?.textContent).toContain('Speaker notes');
    expect(outline?.textContent).toContain('Ziel nennen.');
    expect(outline?.textContent).toContain('<b>Was gut lief</b>');
    expect(outline?.querySelector('b')).toBeNull();
    expect(outline?.querySelector('.slide-outline-sub')?.textContent).toBe('+8 %');
    expect(outline?.querySelector('.slide-outline-heading')?.textContent).toBe('Vorher');
    expect(outline?.querySelectorAll('th').length).toBe(2);
    expect(outline?.querySelectorAll('td')[1]?.textContent).toBe('');
  });

  it('shows the outline of a deck also when its preview failed, and none for other formats', async () => {
    draft = draftOf({ format: 'Pptx', templateKey: 'slides', previewAvailable: false, fields: { slides: [{ layout: 'title', title: 'T' }] } });
    await create();

    expect(query('#draft-no-preview')).not.toBeNull();
    expect(query('#slide-outline')).not.toBeNull();
  });

  it('shows the preview note of each format', async () => {
    await create();
    expect(query('#draft-preview-note')?.textContent).toContain('not Word');
    expect(query('#slide-outline')).toBeNull();
    expect(query('#draft-slide-count')).toBeNull();
  });

  it('shows no sheet count for a Word draft', async () => {
    await create();

    expect(query('#draft-sheet-size')).toBeNull();
  });

  it('shows no card for an order that only has a question yet, and a link into the window on the page', async () => {
    order = orderOf({ state: 'AwaitingAnswer', drafts: [] });
    await create();

    expect(drafts.get).not.toHaveBeenCalled();
    expect(query('#draft-none')).not.toBeNull();
    expect(query('#draft-open-window')?.getAttribute('href')).toBe('/w?order=o1');
  });

  it('asks the window to focus its input when embedded, instead of opening its own field', async () => {
    await create();
    fixture.componentRef.setInput('embedded', true);
    fixture.detectChanges();
    const requested = vi.fn();
    fixture.componentInstance.reviseRequested.subscribe(requested);

    query('#draft-revise')?.click();
    fixture.detectChanges();

    expect(requested).toHaveBeenCalledWith(draft.body);
    expect(query('#draft-revision')).toBeNull();
  });

  it('offers only the download for a released draft', async () => {
    draft = draftOf({ state: 'Released', filingId: 'f1' });
    order = orderOf({ state: 'Released' });
    await create();

    expect(query('#draft-release')).toBeNull();
    expect(query('#draft-revise')).toBeNull();
    expect(query('#draft-discard')).toBeNull();
    query('#draft-download')?.click();
    expect(drafts.downloadFiling).toHaveBeenCalledWith('f1');
  });

  it('shows no placeholder warning and releases at once when the draft holds none', async () => {
    drafts.releaseAndDownload.mockReturnValue(of({ id: 'f1' }));
    await create();

    expect(query('#draft-placeholder-warning')).toBeNull();
    query('#draft-release')?.click();
    expect(drafts.releaseAndDownload).toHaveBeenCalledWith(draft);
  });

  it('warns about open placeholders and offers one input per placeholder labelled with it', async () => {
    draft = draftOf({ placeholders: ['NAME-0001', 'MAIL-0001'] });
    await create();

    expect(query('#draft-placeholder-warning')?.textContent).toContain('2');
    const labels = Array.from(element().querySelectorAll('.placeholder-label')).map((label) => label.textContent?.trim());
    expect(labels).toEqual(['NAME-0001', 'MAIL-0001']);
    expect(query('#placeholder-value-0')?.getAttribute('autocomplete')).toBe('off');
  });

  it('sends the typed values bound to the shown draft, shows the filled draft and empties the form', async () => {
    draft = draftOf({ placeholders: ['NAME-0001', 'MAIL-0001'] });
    const filled = draftOf({ sha256: SHA.replace('a', 'b'), placeholders: ['MAIL-0001'], body: 'Anna' });
    drafts.fillPlaceholders.mockImplementation(() => {
      draft = filled;
      return of(filled);
    });
    await create();

    const input = query('#placeholder-value-0') as HTMLInputElement;
    input.value = '  Anna Muster ';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    query('#placeholder-fill-insert')?.click();
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(drafts.fillPlaceholders).toHaveBeenCalledWith(draftOf({ placeholders: ['NAME-0001', 'MAIL-0001'] }), { 'NAME-0001': 'Anna Muster' });
    expect(orders.get).toHaveBeenCalledTimes(2);
    expect(Array.from(element().querySelectorAll('.placeholder-label')).map((label) => label.textContent?.trim())).toEqual(['MAIL-0001']);
    expect((query('#placeholder-value-0') as HTMLInputElement).value).toBe('');
    expect(preview.open).toHaveBeenCalledTimes(2);
  });

  it('asks once before it releases a draft with open placeholders', async () => {
    draft = draftOf({ placeholders: ['NAME-0001'] });
    drafts.releaseAndDownload.mockReturnValue(of({ id: 'f1' }));
    await create();

    query('#draft-release')?.click();
    fixture.detectChanges();
    expect(drafts.releaseAndDownload).not.toHaveBeenCalled();
    expect(query('#draft-placeholders-question')?.textContent).toContain('Release anyway?');

    query('#draft-placeholders-confirm')?.click();
    expect(drafts.releaseAndDownload).toHaveBeenCalledTimes(1);
  });

  it('cancels the release question without releasing', async () => {
    draft = draftOf({ placeholders: ['NAME-0001'] });
    await create();

    query('#draft-release')?.click();
    fixture.detectChanges();
    query('#draft-placeholders-cancel')?.click();
    fixture.detectChanges();

    expect(drafts.releaseAndDownload).not.toHaveBeenCalled();
    expect(query('#draft-placeholders-question')).toBeNull();
    expect(query('#draft-release')).not.toBeNull();
  });

  it('asks once before it downloads a released draft with placeholders and offers no inputs any more', async () => {
    draft = draftOf({ state: 'Released', filingId: 'f1', placeholders: ['NAME-0001'] });
    order = orderOf({ state: 'Released' });
    await create();

    expect(query('#draft-placeholder-warning')).not.toBeNull();
    expect(query('#placeholder-fill')).toBeNull();
    query('#draft-download')?.click();
    fixture.detectChanges();
    expect(drafts.downloadFiling).not.toHaveBeenCalled();
    expect(query('#draft-placeholders-question')?.textContent).toContain('Download anyway?');

    query('#draft-placeholders-confirm')?.click();
    expect(drafts.downloadFiling).toHaveBeenCalledWith('f1');
  });

  describe('compact (in the chat panel)', () => {
    const createCompact = async (): Promise<void> => {
      orders.get.mockImplementation(() => of(order));
      drafts.get.mockImplementation(() => of(draft));
      fixture = TestBed.createComponent(DraftCardComponent);
      fixture.componentRef.setInput('id', 'o1');
      fixture.componentRef.setInput('compact', true);
      fixture.detectChanges();
      await fixture.whenStable();
      fixture.detectChanges();
    };

    it('shows title, type and state with open and release, but no preview, facts, revise or discard', async () => {
      await createCompact();

      expect(query('#draft-compact-title')?.textContent).toContain('Kündigung');
      expect(query('#draft-format')?.textContent).toContain('Word');
      expect(query('#draft-state')).not.toBeNull();
      expect(query('#draft-open')).not.toBeNull();
      expect(query('#draft-release')).not.toBeNull();
      expect(query('#draft-revise')).toBeNull();
      expect(query('#draft-discard')).toBeNull();
      expect(query('#draft-hash')).toBeNull();
      expect(preview.open).not.toHaveBeenCalled();
    });

    it('asks for the full page with the order id when open is pressed', async () => {
      await createCompact();
      const opened: string[] = [];
      fixture.componentInstance.openRequested.subscribe((id) => opened.push(id));

      query('#draft-open')?.click();

      expect(opened).toEqual(['o1']);
    });

    it('offers the download of a filed draft', async () => {
      draft = draftOf({ state: 'Released', filingId: 'f1' });
      order = orderOf({ state: 'Released' });
      await createCompact();

      query('#draft-download')?.click();

      expect(drafts.downloadFiling).toHaveBeenCalledWith('f1');
      expect(query('#draft-release')).toBeNull();
    });

    it('offers no download in the client’s chat window, which refuses files; opening the order stays', async () => {
      (window as unknown as Record<string, unknown>)['__KC_SHELL__'] = Object.freeze({ contract: 2, frame: true, oneBar: true });
      draft = draftOf({ state: 'Released', filingId: 'f1' });
      order = orderOf({ state: 'Released' });
      try {
        await createCompact();
      } finally {
        delete (window as unknown as Record<string, unknown>)['__KC_SHELL__'];
      }

      expect(query('#draft-download')).toBeNull();
      expect(query('#draft-open')).not.toBeNull();
    });

    it('offers the inputs for open placeholders and asks once before the release', async () => {
      draft = draftOf({ placeholders: ['NAME-0001'] });
      await createCompact();

      expect(query('#placeholder-fill')).not.toBeNull();
      query('#draft-release')?.click();
      fixture.detectChanges();

      expect(drafts.releaseAndDownload).not.toHaveBeenCalled();
      expect(query('#draft-placeholders-question')).not.toBeNull();
    });

    it('shows nothing while the order has no draft yet', async () => {
      order = orderOf({ drafts: [] });
      await createCompact();

      expect(query('#draft-compact')).toBeNull();
      expect(query('#draft-none')).toBeNull();
    });
  });
});