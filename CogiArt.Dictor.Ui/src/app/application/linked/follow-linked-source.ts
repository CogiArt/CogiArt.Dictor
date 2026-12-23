// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Once the session is signed in, asks the linked app for news (at the start and when the window comes to the front, by the library)
 * and reads its name and picture. All of it runs without the owner doing anything. The chat panel only shows the conversation and
 * does not ask. Call it in an injection context (the app initializer).
 */
import { DOCUMENT } from '@angular/common';
import { effect, inject, untracked } from '@angular/core';
import { KcLinkedPictureService, KcLinkedWatchService } from '@cogiart/common/app-link';
import { KcLinkedRefreshService } from '@cogiart/common/core';
import { isPanelPageUrl } from '../../domain/helpers/return-url.helper';
import { SessionState } from '../../domain/models/session/session-state.type';
import { SessionService } from '../session/session.service';
import { BackgroundRequestsService } from '../shared/background-requests.service';
import { SourceNameService } from './source-name.service';

const SIGNED_IN: SessionState = 'SignedIn';

export function followLinkedSourceOnSignIn(): void {
  if (isPanelPageUrl(inject(DOCUMENT).location.pathname)) return;
  const session = inject(SessionService);
  const watch = inject(KcLinkedWatchService);
  const picture = inject(KcLinkedPictureService);
  const sourceName = inject(SourceNameService);
  const background = inject(BackgroundRequestsService);
  const checks = inject(KcLinkedRefreshService).revision;
  effect(() => {
    checks();
    if (session.state() !== SIGNED_IN) return;
    untracked(() =>
      background.run(() => {
        watch.start();
        picture.load();
        sourceName.load();
      }),
    );
  });
}
