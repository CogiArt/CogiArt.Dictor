// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * HTTP calls of the drafts: one draft, its preview PDF (as bytes, so pdf.js never fetches by itself), the release bound to the
 * shown SHA-256 (answers the filing), the values for open placeholders bound to the same SHA-256 (answers the draft made again) and
 * the discard.
 */
import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  ApiRoutes,
  DRAFT_DISCARD_SEGMENT,
  DRAFT_PLACEHOLDERS_SEGMENT,
  DRAFT_PREVIEW_SEGMENT,
  DRAFT_RELEASE_SEGMENT,
} from '../../domain/constants/api-routes.constants';
import { Draft } from '../../domain/models/orders/draft.interface';
import { FillPlaceholdersRequest } from '../../domain/models/orders/fill-placeholders-request.interface';
import { Filing } from '../../domain/models/orders/filing.interface';
import { ReleaseRequest } from '../../domain/models/orders/release-request.interface';

const ARRAY_BUFFER_RESPONSE = 'arraybuffer';

@Injectable({ providedIn: 'root' })
export class DataDraftsService {
  private readonly http = inject(HttpClient);

  getDraft(id: string): Observable<Draft> {
    return this.http.get<Draft>(this.draftUrl(id));
  }

  getPreview(id: string): Observable<ArrayBuffer> {
    return this.http.get(`${this.draftUrl(id)}/${DRAFT_PREVIEW_SEGMENT}`, { responseType: ARRAY_BUFFER_RESPONSE });
  }

  release(id: string, body: ReleaseRequest): Observable<Filing> {
    return this.http.post<Filing>(`${this.draftUrl(id)}/${DRAFT_RELEASE_SEGMENT}`, body);
  }

  discard(id: string): Observable<Draft> {
    return this.http.post<Draft>(`${this.draftUrl(id)}/${DRAFT_DISCARD_SEGMENT}`, null);
  }

  fillPlaceholders(id: string, body: FillPlaceholdersRequest): Observable<Draft> {
    return this.http.post<Draft>(`${this.draftUrl(id)}/${DRAFT_PLACEHOLDERS_SEGMENT}`, body);
  }

  private draftUrl(id: string): string {
    return `${ApiRoutes.DRAFTS}/${encodeURIComponent(id)}`;
  }
}
