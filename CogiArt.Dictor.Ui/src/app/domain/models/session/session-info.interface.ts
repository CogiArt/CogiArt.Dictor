// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { SessionState } from './session-state.type';

export interface SessionInfo {
  readonly state: SessionState;
  readonly passwordMinLength: number;
  readonly passwordMaxLength: number;
  readonly setupCodeRequired: boolean;
  readonly secondFactorRequired: boolean;
  readonly passkeysEnabled: boolean;
  readonly serverMode: boolean;
  readonly signedInVia?: 'Source' | 'Password' | 'EmergencyLink';
  readonly recoveryRestricted?: boolean;
  readonly signInAtHouse?: boolean;
}
