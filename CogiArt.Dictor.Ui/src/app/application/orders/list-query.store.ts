// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The search text and the chosen filter of the header, read by the list the owner looks at. Both start empty on every list.
 */
import { Injectable, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class ListQueryStore {
  readonly term = signal('');
  readonly filter = signal('');

  reset(): void {
    this.term.set('');
    this.filter.set('');
  }
}
