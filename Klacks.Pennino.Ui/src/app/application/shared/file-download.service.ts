// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Starts the download of a file the API sends as an attachment (a filed Word letter): a temporary link with the download attribute
 * is clicked, so the page stays open and the browser saves the file under the name of the Content-Disposition header.
 * @param url - Same-origin address of the download
 */
import { DOCUMENT, inject, Injectable } from '@angular/core';

const LINK_ELEMENT = 'a';

@Injectable({ providedIn: 'root' })
export class FileDownloadService {
  private readonly document = inject(DOCUMENT);

  download(url: string): void {
    const link = this.document.createElement(LINK_ELEMENT);
    link.href = url;
    link.download = '';
    this.document.body.appendChild(link);
    link.click();
    link.remove();
  }
}
