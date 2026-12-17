// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Knows the session state of the owner as the API reports it (GET /api/session: setupDone, signedIn) and runs setup, sign-in and
 * sign-out. Holds nothing secret: the session is the HttpOnly cookie, passwords pass straight through to the request and are never
 * kept. A sign-out marks the session signed out only after the API confirmed it (204).
 * @param state - Last state the API reported; null before the first answer
 * @param checkFailed - True when the last state request did not get an answer (API down or a server error)
 * @param passwordMinLength - Password rule of the API (characters)
 * @param passwordMaxLength - Password rule of the API (characters)
 */
import { inject, Injectable, signal } from '@angular/core';
import { catchError, map, Observable, of, tap } from 'rxjs';
import { PASSWORD_MAX_LENGTH, PASSWORD_MIN_LENGTH } from '../../domain/constants/password-rules.constants';
import { SessionInfo } from '../../domain/models/session/session-info.interface';
import { SessionState } from '../../domain/models/session/session-state.type';
import { DataSessionService } from '../../infrastructure/api/data-session.service';

@Injectable({ providedIn: 'root' })
export class SessionService {
  private readonly api = inject(DataSessionService);

  readonly state = signal<SessionState | null>(null);
  readonly checkFailed = signal(false);
  readonly passwordMinLength = signal(PASSWORD_MIN_LENGTH);
  readonly passwordMaxLength = signal(PASSWORD_MAX_LENGTH);

  refresh(): Observable<SessionState | null> {
    return this.api.getSession().pipe(
      map((info) => this.accept(info)),
      catchError(() => {
        this.checkFailed.set(true);
        return of(null);
      }),
    );
  }

  setup(password: string): Observable<void> {
    return this.api.setup({ password }).pipe(tap(() => this.markSignedIn()));
  }

  login(password: string): Observable<void> {
    return this.api.login({ password }).pipe(tap(() => this.markSignedIn()));
  }

  logout(): Observable<void> {
    return this.api.logout().pipe(tap(() => this.markSignedOut()));
  }

  markSignedOut(): void {
    this.state.set('SignedOut');
  }

  private markSignedIn(): void {
    this.state.set('SignedIn');
  }

  private accept(info: SessionInfo): SessionState {
    const state: SessionState = !info.setupDone ? 'SetupRequired' : info.signedIn ? 'SignedIn' : 'SignedOut';
    this.checkFailed.set(false);
    this.state.set(state);
    return state;
  }
}
