// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * HTTP calls of the filed letters: the list (newest first) and the address of the download of the released Word bytes. The browser
 * itself opens that address, so it carries the app's own API base (KC_OPENED_API_BASE), which differs inside another page.
 */
import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { KC_OPENED_API_BASE } from '@cogiart/common/core';
import { ApiRoutes, FILING_DOWNLOAD_SEGMENT } from '../../domain/constants/api-routes.constants';
import { Filing } from '../../domain/models/orders/filing.interface';

@Injectable({ providedIn: 'root' })
export class DataFilingsService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = inject(KC_OPENED_API_BASE);

  getFilings(): Observable<Filing[]> {
    return this.http.get<Filing[]>(ApiRoutes.FILINGS);
  }

  downloadUrl(id: string): string {
    return `${this.apiBase}${ApiRoutes.FILINGS.slice(ApiRoutes.PREFIX.length)}/${encodeURIComponent(id)}/${FILING_DOWNLOAD_SEGMENT}`;
  }
}
