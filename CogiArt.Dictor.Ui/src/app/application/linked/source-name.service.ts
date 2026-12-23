// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The name of the app Dictor is linked to, as the link itself names it. It is read while signed in and kept for this page only;
 * before the first sign-in of a page the callers take the name the shell gives.
 * @param name - The name, or an empty string while none is known
 * @param load - Reads the link status (signed in only); a failed read keeps what is known
 */
import { inject, Injectable, signal } from '@angular/core';
import { DataAppLinkService } from '@cogiart/common/app-link';

@Injectable({ providedIn: 'root' })
export class SourceNameService {
  private readonly api = inject(DataAppLinkService);
  private readonly known = signal('');

  readonly name = this.known.asReadonly();

  load(): void {
    this.api.status().subscribe({ next: (status) => this.known.set(status.sourceName ?? ''), error: () => undefined });
  }
}
