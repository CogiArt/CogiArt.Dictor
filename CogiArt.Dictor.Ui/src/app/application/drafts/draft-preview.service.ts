// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Loads the preview PDF of a draft and opens it for page-by-page rendering onto canvases (pdf.js, loaded on first use).
 * @param draftId - The draft whose preview is shown
 */
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { PdfPages } from '../../domain/models/preview/pdf-pages.interface';
import { DataDraftsService } from '../../infrastructure/api/data-drafts.service';
import { PdfRendererService } from '../../infrastructure/pdf/pdf-renderer.service';

@Injectable({ providedIn: 'root' })
export class DraftPreviewService {
  private readonly api = inject(DataDraftsService);
  private readonly renderer = inject(PdfRendererService);

  async open(draftId: string): Promise<PdfPages> {
    const bytes = await firstValueFrom(this.api.getPreview(draftId));
    return this.renderer.open(bytes);
  }
}
