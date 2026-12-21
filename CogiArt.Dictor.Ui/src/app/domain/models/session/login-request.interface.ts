// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

export interface LoginRequest {
  readonly password: string;
  readonly code?: string;
  readonly recoveryCode?: string;
}
