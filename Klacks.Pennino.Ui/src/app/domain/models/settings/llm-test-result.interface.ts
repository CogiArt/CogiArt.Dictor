// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

export interface LlmTestResult {
  readonly ok: boolean;
  readonly error: string | null;
}
