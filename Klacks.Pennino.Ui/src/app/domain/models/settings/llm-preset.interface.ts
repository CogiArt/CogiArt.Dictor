// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

export interface LlmPreset {
  readonly key: string;
  readonly nameKey: string;
  readonly baseUrl: string;
  readonly modelName: string;
  readonly requiresKey: boolean;
}
