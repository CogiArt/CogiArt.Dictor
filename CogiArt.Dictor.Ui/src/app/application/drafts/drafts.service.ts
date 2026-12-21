// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Page service of the draft card: one draft, its release bound to the SHA-256 shown to the owner (then the download of the filed
 * bytes starts), its discard, the values for its open placeholders (bound to the shown SHA-256; nothing is kept here), and the
 * download of an already filed draft.
 */
import { inject, Injectable } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { Draft } from '../../domain/models/orders/draft.interface';
import { Filing } from '../../domain/models/orders/filing.interface';
import { DataDraftsService } from '../../infrastructure/api/data-drafts.service';
import { DataFilingsService } from '../../infrastructure/api/data-filings.service';
import { FileDownloadService } from '../shared/file-download.service';

@Injectable({ providedIn: 'root' })
export class DraftsService {
  private readonly api = inject(DataDraftsService);
  private readonly filings = inject(DataFilingsService);
  private readonly downloads = inject(FileDownloadService);

  get(id: string): Observable<Draft> {
    return this.api.getDraft(id);
  }

  releaseAndDownload(draft: Draft): Observable<Filing> {
    return this.api.release(draft.id, { sha256: draft.sha256 }).pipe(tap((filing) => this.downloadFiling(filing.id)));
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
