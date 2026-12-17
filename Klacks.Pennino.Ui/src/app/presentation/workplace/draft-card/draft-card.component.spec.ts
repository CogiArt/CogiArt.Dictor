// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { DraftPreviewService } from '../../../application/drafts/draft-preview.service';
import { DraftsService } from '../../../application/drafts/drafts.service';
import { OrdersService } from '../../../application/orders/orders.service';
import { Draft } from '../../../domain/models/orders/draft.interface';
import { OrderDetail } from '../../../domain/models/orders/order-detail.interface';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { DraftCardComponent } from './draft-card.component';

const SHA = 'abcdef0123456789abcdef0123456789abcdef0123456789abcdef0123456789';

const draftOf = (changes: Partial<Draft> = {}): Draft => ({
  id: 'd1',
  orderId: 'o1',
  round: 1,
  state: 'AwaitingRelease',
  createdUtc: '2026-12-16T22:57:07.123Z',
  composedBy: 'Verbatim',
  composeWarning: 'None',
  subject: 'Kündigung',
  salutation: '',
  closing: '',
  body: '# Kündigung\n\nHiermit kündige ich.',
  sha256: SHA,
  sizeBytes: 6543,
  previewAvailable: true,
  filingId: null,
  ...changes,
});

const orderOf = (changes: Partial<OrderDetail> = {}): OrderDetail => ({
  id: 'o1',
  createdUtc: '2026-12-16T22:57:07.123Z',
  templateKey: 'letter-de',
  subject: 'Kündigung',
  sender: '',
  recipient: '',
  place: '',
  salutation: '',
  closing: '',
  signature: '',
  useModel: false,
  state: 'Open',
  currentRound: 1,
  messages: [],
  drafts: [{ id: 'd1', round: 1, state: 'AwaitingRelease', createdUtc: '2026-12-16T22:57:07.123Z', previewAvailable: true }],
  ...changes,
});

describe('DraftCardComponent', () => {
  let fixture: ComponentFixture<DraftCardComponent>;
  let draft: Draft;
  let order: OrderDetail;
  const orders = { get: vi.fn(), revise: vi.fn() };
  const drafts = { get: vi.fn(), releaseAndDownload: vi.fn(), discard: vi.fn(), downloadFiling: vi.fn() };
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

  it('releases the shown draft (with its hash) through the release command and reloads the order', async () => {
    drafts.releaseAndDownload.mockReturnValue(of({ id: 'f1' }));
    await create();

    query('#draft-release')?.click();

    expect(drafts.releaseAndDownload).toHaveBeenCalledWith(draft);
    expect(orders.get).toHaveBeenCalledTimes(2);
  });

  it('says "no preview" when the draft has none, opens no preview and still offers the release', async () => {
    draft = draftOf({ previewAvailable: false });
    await create();

    expect(query('#draft-no-preview')).not.toBeNull();
    expect(preview.open).not.toHaveBeenCalled();
    expect(query('#draft-release')).not.toBeNull();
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

  it('prefills a revision of a verbatim order with the body and sends it as a new round', async () => {
    orders.revise.mockReturnValue(of(draftOf({ id: 'd2', round: 2 })));
    await create();

    query('#draft-revise')?.click();
    fixture.detectChanges();
    expect(fixture.componentInstance.revisionText()).toBe(draft.body);

    fixture.componentInstance.revisionText.set('Neuer Text');
    query('#draft-revision-send')?.click();
    expect(orders.revise).toHaveBeenCalledWith('o1', 'Neuer Text');
  });

  it('starts an empty change request for a model order', async () => {
    order = orderOf({ useModel: true });
    await create();

    query('#draft-revise')?.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.revisionText()).toBe('');
    expect(query('label[for="draft-revision"]')?.textContent).toContain('model');
  });

  it('shows the warning of a model answer that could not be used', async () => {
    draft = draftOf({ composedBy: 'Model', composeWarning: 'ModelTruncated' });
    await create();

    expect(query('#draft-warning')?.textContent).toContain('cut');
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
});
