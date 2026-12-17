// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * HTTP calls of the owner's own details (sender, place, signature, document language), read and saved as one row.
 */
import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiRoutes } from '../../domain/constants/api-routes.constants';
import { Profile } from '../../domain/models/settings/profile.interface';

@Injectable({ providedIn: 'root' })
export class DataProfileService {
  private readonly http = inject(HttpClient);

  get(): Observable<Profile> {
    return this.http.get<Profile>(ApiRoutes.SETTINGS_PROFILE);
  }

  save(profile: Profile): Observable<Profile> {
    return this.http.put<Profile>(ApiRoutes.SETTINGS_PROFILE, profile);
  }
}
