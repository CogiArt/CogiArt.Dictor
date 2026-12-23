// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Loads the owner's theme and UI language from the server (CogiArt.Common PreferenceSyncService) each time the session becomes signed
 * in: at the start of a window with a running session and after setup or sign-in. Before that the browser copy applies, so the
 * sign-in page already shows the last choice; signed out, nothing is requested (the API would answer 401). Call it in an injection
 * context (the app initializer).
 */
import { effect, inject, untracked } from '@angular/core';
import { PreferenceSyncService } from '@cogiart/common/appearance';
import { SessionState } from '../../domain/models/session/session-state.type';
import { SessionService } from '../session/session.service';
import { BackgroundRequestsService } from '../shared/background-requests.service';

const SIGNED_IN: SessionState = 'SignedIn';

export function loadPreferencesOnSignIn(): void {
  const session = inject(SessionService);
  const preferences = inject(PreferenceSyncService);
  const background = inject(BackgroundRequestsService);
  effect(() => {
    if (session.state() === SIGNED_IN) untracked(() => background.run(() => preferences.load()));
  });
}
