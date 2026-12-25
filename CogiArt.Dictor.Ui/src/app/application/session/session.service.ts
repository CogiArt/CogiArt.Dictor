// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Knows the session state of the owner as the sign-in kit of CogiArt.Common reports it (GET /api/session: state, password rules,
 * whether the sign-in needs an authenticator code) and runs setup, sign-in, sign-out and the password change (the API ends the
 * owner's other sessions, this one stays signed in). Holds nothing secret: the session is the HttpOnly cookie, passwords pass
 * straight through to the request and are never kept. A sign-out marks the session signed out only after the API confirmed it (204).
 * @param state - Last state the API reported; null before the first answer
 * @param checkFailed - True when the last state request did not get an answer (API down or a server error)
 * @param passwordMinLength - Password rule of the API (characters)
 * @param passwordMaxLength - Password rule of the API (characters)
 * @param secondFactorRequired - True when the owner has an authenticator: the sign-in then needs its code or a recovery code
 * @param setupCodeRequired - True when the setup asks for the setup code (server mode)
 * @param passkeysEnabled - True when the API offers passkeys
 * @param serverMode - True when the API runs as a server, false for a local install
 * @param throughSource - True when the session came from the app that signs in for this one, false for the own password
 * @param throughEmergencyLink - True when an emergency link opened the session
 * @param recoveryRestricted - True when the API reported the session as restricted; the library's frame shows its notice by the same value
 * @param signInAtHouse - True when the owner signs in at the house: Dictor then takes no password of its own
 */
import { inject, Injectable, signal } from '@angular/core';
import { catchError, map, Observable, of, tap } from 'rxjs';
import { kcSessionKindOf, SessionSignedInVia, SessionSignedInViaValue } from '@cogiart/common/auth';
import { KcSessionRestrictionService } from '@cogiart/common/core';
import { PASSWORD_MAX_LENGTH, PASSWORD_MIN_LENGTH } from '../../domain/constants/password-rules.constants';
import { loginRequest } from '../../domain/helpers/login-request.helper';
import { SessionInfo } from '../../domain/models/session/session-info.interface';
import { SessionState } from '../../domain/models/session/session-state.type';
import { DataSessionService } from '../../infrastructure/api/data-session.service';

@Injectable({ providedIn: 'root' })
export class SessionService {
  private readonly api = inject(DataSessionService);
  private readonly restriction = inject(KcSessionRestrictionService);

  readonly state = signal<SessionState | null>(null);
  readonly checkFailed = signal(false);
  readonly passwordMinLength = signal(PASSWORD_MIN_LENGTH);
  readonly passwordMaxLength = signal(PASSWORD_MAX_LENGTH);
  readonly secondFactorRequired = signal(false);
  readonly setupCodeRequired = signal(false);
  readonly passkeysEnabled = signal(false);
  readonly serverMode = signal(false);
  readonly throughSource = signal(false);
  readonly throughEmergencyLink = signal(false);
  readonly recoveryRestricted = this.restriction.restricted;
  readonly signInAtHouse = signal(false);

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

  login(password: string, secondFactor?: string): Observable<void> {
    return this.api.login(loginRequest(password, secondFactor)).pipe(tap(() => this.markSignedIn()));
  }

  logout(): Observable<void> {
    return this.api.logout().pipe(tap(() => this.markSignedOut()));
  }

  changePassword(currentPassword: string, newPassword: string): Observable<void> {
    return this.api.changePassword({ currentPassword, newPassword });
  }

  markSignedOut(): void {
    this.restriction.set(false);
    this.state.set('SignedOut');
  }

  private markSignedIn(): void {
    this.openedThrough(SessionSignedInViaValue.PASSWORD);
    this.state.set('SignedIn');
  }

  private accept(info: SessionInfo): SessionState {
    this.checkFailed.set(false);
    this.passwordMinLength.set(info.passwordMinLength);
    this.passwordMaxLength.set(info.passwordMaxLength);
    this.secondFactorRequired.set(info.secondFactorRequired);
    this.setupCodeRequired.set(info.setupCodeRequired);
    this.passkeysEnabled.set(info.passkeysEnabled);
    this.serverMode.set(info.serverMode);
    this.signInAtHouse.set(info.signInAtHouse === true);
    this.openedThrough(info.signedInVia);
    this.restriction.set(info.recoveryRestricted === true);
    this.state.set(info.state);
    return info.state;
  }

  private openedThrough(signedInVia: SessionSignedInVia | undefined): void {
    this.throughSource.set(signedInVia === SessionSignedInViaValue.SOURCE);
    this.throughEmergencyLink.set(signedInVia === SessionSignedInViaValue.EMERGENCY_LINK);
    this.restriction.setKind(kcSessionKindOf({ signedInVia, signInAtHouse: this.signInAtHouse() }));
  }
}
