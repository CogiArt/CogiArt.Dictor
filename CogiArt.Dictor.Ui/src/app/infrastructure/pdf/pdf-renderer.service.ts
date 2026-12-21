// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Renders a PDF (the preview of a draft) page by page onto canvases with pdf.js. pdf.js is loaded on first use (dynamic import),
 * so it stays out of the initial bundle; its worker is the bundled same-origin script pdf.worker.ts, started once. The bytes are
 * passed in, so pdf.js never fetches anything itself. A page is drawn at the given CSS width times the device pixel ratio, so it
 * stays sharp; the canvas gets its pixel size through its width and height properties. All documents share the one worker port,
 * and pdf.js refuses a new document while an earlier one is still being destroyed, so open waits for the last destroy.
 * @param data - The PDF bytes
 */
import { Injectable } from '@angular/core';
import { PdfPages } from '../../domain/models/preview/pdf-pages.interface';

const UNIT_SCALE = 1;
const DEFAULT_PIXEL_RATIO = 1;

@Injectable({ providedIn: 'root' })
export class PdfRendererService {
  private pendingDestroy: Promise<void> = Promise.resolve();

  async open(data: ArrayBuffer): Promise<PdfPages> {
    await this.pendingDestroy;
    const pdfjs = await import('pdfjs-dist');
    if (!pdfjs.GlobalWorkerOptions.workerPort) {
      pdfjs.GlobalWorkerOptions.workerPort = new Worker(new URL('./pdf.worker', import.meta.url), { type: 'module' });
    }
    const task = pdfjs.getDocument({ data: new Uint8Array(data), enableXfa: false });
    const document = await task.promise;
    return {
      pageCount: document.numPages,
      renderPage: async (pageNumber, canvas, cssWidth) => {
        const page = await document.getPage(pageNumber);
        const pixelRatio = globalThis.devicePixelRatio || DEFAULT_PIXEL_RATIO;
        const scale = (cssWidth / page.getViewport({ scale: UNIT_SCALE }).width) * pixelRatio;
        const viewport = page.getViewport({ scale });
        canvas.width = Math.floor(viewport.width);
        canvas.height = Math.floor(viewport.height);
        await page.render({ canvas, viewport }).promise;
      },
      destroy: () => {
        this.pendingDestroy = task.destroy().catch(() => undefined);
      },
    };
  }
}
