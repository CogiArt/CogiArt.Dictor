// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Page service of the owner's own details: sender, place, signature and the default document language.
 */
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { Profile } from '../../domain/models/settings/profile.interface';
import { DataProfileService } from '../../infrastructure/api/data-profile.service';

@Injectable({ providedIn: 'root' })
export class ProfileService {
  private readonly api = inject(DataProfileService);

  get(): Observable<Profile> {
    return this.api.get();
  }

  save(profile: Profile): Observable<Profile> {
    return this.api.save(profile);
  }
}
