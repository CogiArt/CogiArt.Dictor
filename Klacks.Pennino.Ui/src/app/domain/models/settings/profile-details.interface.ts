// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { Profile } from './profile.interface';

export interface ProfileDetails extends Profile {
  readonly languages: readonly string[];
  readonly countries: readonly string[];
}
