// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Stands in for the SessionStateService of CogiArt.Common, so the library's parts (the step-up hint in the AI provider dialog, which
 * names this app's OWN password after a sign-in through the source) see the session Dictor already loaded. It reads Dictor's
 * SessionService and never asks the API a second time. endedElsewhere follows the library: the server decides whether an end another
 * window told of still holds, and when it cannot be read in time the end counts.
 */
import { computed, inject, Injectable, signal } from '@angular/core';
import { Observable, switchMap, catchError, of, map, timeout } from 'rxjs';
import { KC_SIGN_OUT_WAIT_MS, SessionSignedInVia, SessionSignedInViaValue, SessionState, SessionStateService } from '@cogiart/common/auth';
import { SessionService } from './session.service';

@Injectable()
export class LibrarySessionStateService implements Pick<SessionStateService, keyof SessionStateService> {
  private readonly session = inject(SessionService);

  readonly state = computed<SessionState | null>(() => {
    const state = this.session.state();
    if (state === null) {
      return null;
    }
    return {
      state,
      passwordMinLength: this.session.passwordMinLength(),
      passwordMaxLength: this.session.passwordMaxLength(),
      secondFactorRequired: this.session.secondFactorRequired(),
      setupCodeRequired: this.session.setupCodeRequired(),
      passkeysEnabled: this.session.passkeysEnabled(),
      serverMode: this.session.serverMode(),
      signedInVia: this.signedInVia(),
      recoveryRestricted: this.session.recoveryRestricted(),
      signInAtHouse: this.session.signInAtHouse(),
    };
  });

  readonly errorKey = signal<string | null>(null).asReadonly();

  private signedInVia(): SessionSignedInVia {
    if (this.session.throughEmergencyLink()) return SessionSignedInViaValue.EMERGENCY_LINK;
    return this.session.throughSource() ? SessionSignedInViaValue.SOURCE : SessionSignedInViaValue.PASSWORD;
  }

  load(): Observable<SessionState | null> {
    return this.session.refresh().pipe(map(() => this.state()));
  }

  markSignedOut(): void {
    this.session.markSignedOut();
  }

  endedElsewhere(): Observable<SessionState | null> {
    return this.session.refresh().pipe(
      timeout({ first: KC_SIGN_OUT_WAIT_MS, with: () => of(null) }),
      map((read) => {
        if (read === null) this.markSignedOut();
        return this.state();
      }),
    );
  }

  signOut(): Observable<SessionState | null> {
    return this.session.logout().pipe(
      catchError(() => of(undefined)),
      switchMap(() => this.load()),
    );
  }
}
