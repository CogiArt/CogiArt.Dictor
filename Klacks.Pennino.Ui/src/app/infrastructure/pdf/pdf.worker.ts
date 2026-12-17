// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The pdf.js worker, bundled by the Angular build as an own same-origin script (no CDN, no blob: worker), so the API's
 * Content-Security-Policy (script-src 'self') allows it. Loading the module starts the worker's message handler.
 */
import 'pdfjs-dist/build/pdf.worker.min.mjs';
