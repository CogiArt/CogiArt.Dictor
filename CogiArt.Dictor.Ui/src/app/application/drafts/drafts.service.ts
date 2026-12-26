// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Page service of the draft card: one draft, its release bound to the SHA-256 shown to the owner (then the download of the filed
 * bytes starts; inside another page the owner says yes in Dictor's own window, and nothing is emitted when the draft is not released
 * after it), its discard, the values for its open placeholders (bound to the shown SHA-256; nothing is kept here), and the
 * download of an already filed draft.
 */
import { inject, Injectable } from '@angular/core';
import { EMPTY, map, Observable, of, switchMap, tap } from 'rxjs';
import { CONFIRM_DRAFT_PREFIX } from '../../domain/constants/confirm-references.constants';
import { Draft } from '../../domain/models/orders/draft.interface';
import { DataDraftsService } from '../../infrastructure/api/data-drafts.service';
import { DataFilingsService } from '../../infrastructure/api/data-filings.service';
import { FileDownloadService } from '../shared/file-download.service';
import { OwnWindowConfirmService } from '../shared/own-window-confirm.service';

@Injectable({ providedIn: 'root' })
export class DraftsService {
  private readonly api = inject(DataDraftsService);
  private readonly filings = inject(DataFilingsService);
  private readonly downloads = inject(FileDownloadService);
  private readonly ownWindow = inject(OwnWindowConfirmService);

  get(id: string): Observable<Draft> {
    return this.api.getDraft(id);
  }

  /** Emits the id of the filing. */
  releaseAndDownload(draft: Draft): Observable<string> {
    const released = this.ownWindow.needed
      ? this.ownWindow.ask(CONFIRM_DRAFT_PREFIX + draft.id).pipe(
          switchMap(() => this.api.getDraft(draft.id)),
          switchMap(({ filingId }) => (filingId ? of(filingId) : EMPTY)),
        )
      : this.api.release(draft.id, { sha256: draft.sha256 }).pipe(map((filing) => filing.id));
    return released.pipe(tap((filingId) => this.downloadFiling(filingId)));
  }

  discard(id: string): Observable<Draft> {
    return this.api.discard(id);
  }

  fillPlaceholders(draft: Draft, values: Readonly<Record<string, string>>): Observable<Draft> {
    return this.api.fillPlaceholders(draft.id, { sha256: draft.sha256, values });
  }

  downloadFiling(filingId: string): void {
    this.downloads.download(this.filings.downloadUrl(filingId));
  }
}
