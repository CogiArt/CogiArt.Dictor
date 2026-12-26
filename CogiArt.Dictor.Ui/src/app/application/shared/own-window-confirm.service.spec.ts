// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { TestBed } from '@angular/core/testing';
import { KC_FRAME_OUTSIDE } from '@cogiart/common/frame/outside';
import { EMPTY, of } from 'rxjs';
import { Draft } from '../../domain/models/orders/draft.interface';
import { DataDraftsService } from '../../infrastructure/api/data-drafts.service';
import { DataFilingsService } from '../../infrastructure/api/data-filings.service';
import { DataOrdersService } from '../../infrastructure/api/data-orders.service';
import { DraftsService } from '../drafts/drafts.service';
import { OrderPostingService } from '../orders/order-posting.service';
import { OrdersService } from '../orders/orders.service';
import { FileDownloadService } from './file-download.service';

const DRAFT = { id: 'd1', sha256: 'abc', filingId: null } as Draft;

describe('the yes in a window of its own', () => {
  const drafts = { getDraft: vi.fn(), release: vi.fn() };
  const orders = { revise: vi.fn() };
  const downloads = { download: vi.fn() };
  const confirm = vi.fn();
  const settle = (): Promise<void> => new Promise((resolve) => setTimeout(resolve));

  const start = (inFrame: boolean): void => {
    vi.resetAllMocks();
    confirm.mockResolvedValue(undefined);
    orders.revise.mockReturnValue(EMPTY);
    TestBed.configureTestingModule({
      providers: [
        { provide: DataDraftsService, useValue: drafts },
        { provide: DataOrdersService, useValue: orders },
        { provide: DataFilingsService, useValue: { downloadUrl: (id: string) => `/filings/${id}` } },
        { provide: FileDownloadService, useValue: downloads },
        ...(inFrame ? [{ provide: KC_FRAME_OUTSIDE, useValue: { confirm } }] : []),
      ],
    });
  };

  afterEach(() => TestBed.resetTestingModule());

  it('opens for the release inside another page, and the filed draft is downloaded', async () => {
    start(true);
    drafts.getDraft.mockReturnValue(of({ ...DRAFT, filingId: 'f1' }));
    const released = vi.fn();

    TestBed.inject(DraftsService).releaseAndDownload(DRAFT).subscribe(released);
    expect(confirm).toHaveBeenCalledWith({ at: 'Dictor', kind: 'confirm', ref: 'draft-d1' });
    expect(drafts.getDraft).not.toHaveBeenCalled();
    await settle();

    expect(released).toHaveBeenCalledWith('f1');
    expect(downloads.download).toHaveBeenCalledWith('/filings/f1');
    expect(drafts.release).not.toHaveBeenCalled();
  });

  it('reports no release when the draft still waits after the window is gone', async () => {
    start(true);
    drafts.getDraft.mockReturnValue(of(DRAFT));
    const released = vi.fn();
    const ended = vi.fn();

    TestBed.inject(DraftsService).releaseAndDownload(DRAFT).subscribe({ next: released, complete: ended });
    await settle();

    expect(released).not.toHaveBeenCalled();
    expect(ended).toHaveBeenCalled();
    expect(downloads.download).not.toHaveBeenCalled();
  });

  it('is not used on the own page', () => {
    start(false);
    drafts.release.mockReturnValue(of({ id: 'f1' }));

    TestBed.inject(DraftsService).releaseAndDownload(DRAFT).subscribe();

    expect(drafts.release).toHaveBeenCalledWith('d1', { sha256: 'abc' });
    expect(downloads.download).toHaveBeenCalledWith('/filings/f1');
  });

  it.each([
    ['the bar', () => TestBed.inject(OrderPostingService).revise('o7', 'Kürzer', [], true)],
    ['the draft card', () => TestBed.inject(OrdersService).revise('o7', 'Kürzer', true)],
  ])('comes before a revision with typed-in values from %s', async (_name, revise) => {
    start(true);

    revise().subscribe();
    expect(confirm).toHaveBeenCalledWith({ at: 'Dictor', kind: 'confirm', ref: 'values-o7' });
    expect(orders.revise).not.toHaveBeenCalled();
    await settle();

    expect(orders.revise.mock.calls[0].slice(0, 2)).toEqual(['o7', { text: 'Kürzer', confirmInsertedValues: true }]);
  });

  it('is not asked for a revision without them', () => {
    start(true);

    TestBed.inject(OrdersService).revise('o7', 'Kürzer').subscribe();

    expect(confirm).not.toHaveBeenCalled();
    expect(orders.revise).toHaveBeenCalledWith('o7', { text: 'Kürzer' });
  });
});
