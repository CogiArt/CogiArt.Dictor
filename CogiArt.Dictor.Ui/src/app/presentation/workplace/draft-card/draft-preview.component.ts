// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Shows every page of the preview PDF of a draft on its own canvas (pdf.js). The canvases are declared in the template, one per
 * page; once they exist, each page is drawn at the width of the preview column. When the preview cannot be loaded or drawn, the
 * component says so (the draft can still be released). pdf.js is loaded with import(), which the router does not see: when that part
 * is gone after an update, the page is loaded in full (KcReloadAfterUpdateService). The opened document is closed when the draft changes or the card ends.
 * @param draftId - The draft whose preview is shown
 * @param version - Changes when the draft's files were made again (its SHA-256), so the preview is loaded again
 */
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  signal,
  untracked,
  viewChildren,
} from '@angular/core';
import { Router } from '@angular/router';
import { kcIsChunkLoadError, KcReloadAfterUpdateService } from '@cogiart/common/reload';
import { TranslateModule } from '@ngx-translate/core';
import { DraftPreviewService } from '../../../application/drafts/draft-preview.service';
import { PdfPages } from '../../../domain/models/preview/pdf-pages.interface';
import { PREVIEW_FALLBACK_WIDTH_PX } from './draft-preview.constants';

type PreviewPhase = 'loading' | 'ready' | 'failed';

@Component({
  selector: 'app-draft-preview',
  imports: [TranslateModule],
  templateUrl: './draft-preview.component.html',
  styleUrl: './draft-preview.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DraftPreviewComponent {
  private readonly preview = inject(DraftPreviewService);
  private readonly reloadAfterUpdate = inject(KcReloadAfterUpdateService);
  private readonly router = inject(Router);
  private readonly canvases = viewChildren<ElementRef<HTMLCanvasElement>>('pageCanvas');
  private readonly document = signal<PdfPages | null>(null);
  private loadNumber = 0;

  readonly draftId = input.required<string>();
  readonly version = input('');
  readonly phase = signal<PreviewPhase>('loading');
  readonly pages = signal<number[]>([]);

  constructor() {
    effect(() => {
      const draftId = this.draftId();
      this.version();
      untracked(() => this.load(draftId));
    });
    effect(() => {
      const document = this.document();
      const canvases = this.canvases();
      if (document && canvases.length === document.pageCount) {
        untracked(() => void this.draw(document, canvases.map((canvas) => canvas.nativeElement)));
      }
    });
    inject(DestroyRef).onDestroy(() => this.close());
  }

  private load(draftId: string): void {
    this.close();
    const current = ++this.loadNumber;
    this.phase.set('loading');
    this.pages.set([]);
    this.preview.open(draftId).then(
      (document) => {
        if (current !== this.loadNumber) {
          document.destroy();
          return;
        }
        this.pages.set(Array.from({ length: document.pageCount }, (_, index) => index + 1));
        this.document.set(document);
        this.phase.set('ready');
      },
      (error: unknown) => {
        if (current !== this.loadNumber) return;
        this.phase.set('failed');
        if (kcIsChunkLoadError(error)) this.reloadAfterUpdate.open(this.router.url);
      },
    );
  }

  private async draw(document: PdfPages, canvases: HTMLCanvasElement[]): Promise<void> {
    try {
      for (const [index, canvas] of canvases.entries()) {
        await document.renderPage(index + 1, canvas, canvas.parentElement?.clientWidth || PREVIEW_FALLBACK_WIDTH_PX);
      }
    } catch {
      if (this.document() === document) this.phase.set('failed');
    }
  }

  private close(): void {
    this.document()?.destroy();
    this.document.set(null);
  }
}
