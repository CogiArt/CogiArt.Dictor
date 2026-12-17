// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * HTTP calls of the filed letters: the list (newest first) and the address of the download of the released Word bytes.
 */
import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiRoutes, FILING_DOWNLOAD_SEGMENT } from '../../domain/constants/api-routes.constants';
import { Filing } from '../../domain/models/orders/filing.interface';

@Injectable({ providedIn: 'root' })
export class DataFilingsService {
  private readonly http = inject(HttpClient);

  getFilings(): Observable<Filing[]> {
    return this.http.get<Filing[]>(ApiRoutes.FILINGS);
  }

  downloadUrl(id: string): string {
    return `${ApiRoutes.FILINGS}/${encodeURIComponent(id)}/${FILING_DOWNLOAD_SEGMENT}`;
  }
}
