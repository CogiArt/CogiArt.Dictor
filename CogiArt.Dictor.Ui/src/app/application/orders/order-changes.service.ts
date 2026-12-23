// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Tells the lists of this window that an order was released, discarded, filled or revised here, so that they load again.
 */
import { Injectable } from '@angular/core';
import { Observable, Subject } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class OrderChangesService {
  private readonly changes = new Subject<void>();

  readonly changed: Observable<void> = this.changes.asObservable();

  notify(): void {
    this.changes.next();
  }
}
