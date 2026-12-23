// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Marks the requests of work that runs without the owner doing anything (a list loaded again on focus, the bar's refreshes, the
 * preference load), so that the server does not count them as use of the sign-in. Requests are marked when they are subscribed
 * inside run, which is synchronous for HttpClient.
 * @param run - Does the work; its requests are marked
 * @param active - True while the work runs
 */
import { Injectable } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class BackgroundRequestsService {
  private depth = 0;

  get active(): boolean {
    return this.depth > 0;
  }

  run<T>(work: () => T): T {
    this.depth++;
    try {
      return work();
    } finally {
      this.depth--;
    }
  }
}
