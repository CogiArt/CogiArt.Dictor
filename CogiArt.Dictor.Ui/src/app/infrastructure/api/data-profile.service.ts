// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * HTTP calls of the owner's own details (sender, place, country, signature, document language; the answer adds the
 * offered languages and countries), read and saved as one row.
 */
import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiRoutes } from '../../domain/constants/api-routes.constants';
import { ProfileDetails } from '../../domain/models/settings/profile-details.interface';
import { Profile } from '../../domain/models/settings/profile.interface';

@Injectable({ providedIn: 'root' })
export class DataProfileService {
  private readonly http = inject(HttpClient);

  get(): Observable<ProfileDetails> {
    return this.http.get<ProfileDetails>(ApiRoutes.SETTINGS_PROFILE);
  }

  save(profile: Profile): Observable<ProfileDetails> {
    return this.http.put<ProfileDetails>(ApiRoutes.SETTINGS_PROFILE, profile);
  }
}
