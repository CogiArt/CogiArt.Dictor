// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Tells a page that the client shell folded it away and keeps it loaded (marker keepsOnFold, contract 2): the message "folded" of
 * the shell, or the page becoming hidden (fold and role switch alike). The page stops recording and reading aloud and keeps
 * everything else. In an older shell, which loads the bar again, and in a plain browser it never says anything. The shell posts the
 * message only to a page that reported itself as a receiver of hand-overs, which Dictor does not yet; the visibility covers it.
 * @param folded$ - Emits on each of the two signals; listens only while subscribed
 */
import { DOCUMENT } from '@angular/common';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { isShellFoldedMessage, shellKeepsOnFold } from '../../domain/helpers/shell-window.helper';

@Injectable({ providedIn: 'root' })
export class ShellFoldService {
  private readonly document = inject(DOCUMENT);

  readonly folded$ = new Observable<void>((subscriber) => {
    const view = this.document.defaultView;
    if (view === null || !shellKeepsOnFold(view)) return undefined;
    const webview = (view as unknown as { chrome?: { webview?: EventTarget } }).chrome?.webview;
    const onMessage = (event: Event): void => {
      if (isShellFoldedMessage((event as MessageEvent<unknown>).data)) subscriber.next();
    };
    const onVisibilityChange = (): void => {
      if (this.document.visibilityState === 'hidden') subscriber.next();
    };
    webview?.addEventListener('message', onMessage);
    this.document.addEventListener('visibilitychange', onVisibilityChange);
    return () => {
      webview?.removeEventListener('message', onMessage);
      this.document.removeEventListener('visibilitychange', onVisibilityChange);
    };
  });
}
