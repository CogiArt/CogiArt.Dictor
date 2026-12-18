// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Page service of the owner's own details: sender, place, country (date and number format of the documents),
 * signature and the default document language, read together with the languages and countries the settings offer.
 */
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ProfileDetails } from '../../domain/models/settings/profile-details.interface';
import { Profile } from '../../domain/models/settings/profile.interface';
import { DataProfileService } from '../../infrastructure/api/data-profile.service';

@Injectable({ providedIn: 'root' })
export class ProfileService {
  private readonly api = inject(DataProfileService);

  get(): Observable<ProfileDetails> {
    return this.api.get();
  }

  save(profile: Profile): Observable<ProfileDetails> {
    return this.api.save(profile);
  }
}
