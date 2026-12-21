// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Page service of the filed letters: the list (newest first) and the download of the released Word bytes of one filing.
 */
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { Filing } from '../../domain/models/orders/filing.interface';
import { DataFilingsService } from '../../infrastructure/api/data-filings.service';
import { FileDownloadService } from '../shared/file-download.service';

@Injectable({ providedIn: 'root' })
export class FilingsService {
  private readonly api = inject(DataFilingsService);
  private readonly downloads = inject(FileDownloadService);

  list(): Observable<Filing[]> {
    return this.api.getFilings();
  }

  download(filingId: string): void {
    this.downloads.download(this.api.downloadUrl(filingId));
  }
}
