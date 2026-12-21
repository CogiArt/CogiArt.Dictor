// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * HTTP calls of the owner session: state, first-start setup, sign-in, sign-out of this browser and the password change (the API
 * ends every other session of the owner when it succeeds).
 */
import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiRoutes } from '../../domain/constants/api-routes.constants';
import { LoginRequest } from '../../domain/models/session/login-request.interface';
import { PasswordChangeRequest } from '../../domain/models/session/password-change-request.interface';
import { PasswordRequest } from '../../domain/models/session/password-request.interface';
import { SessionInfo } from '../../domain/models/session/session-info.interface';

@Injectable({ providedIn: 'root' })
export class DataSessionService {
  private readonly http = inject(HttpClient);

  getSession(): Observable<SessionInfo> {
    return this.http.get<SessionInfo>(ApiRoutes.SESSION);
  }

  setup(body: PasswordRequest): Observable<void> {
    return this.http.post<void>(ApiRoutes.SESSION_SETUP, body);
  }

  login(body: LoginRequest): Observable<void> {
    return this.http.post<void>(ApiRoutes.SESSION_LOGIN, body);
  }

  logout(): Observable<void> {
    return this.http.post<void>(ApiRoutes.SESSION_LOGOUT, null);
  }

  changePassword(body: PasswordChangeRequest): Observable<void> {
    return this.http.post<void>(ApiRoutes.SESSION_PASSWORD, body);
  }
}
