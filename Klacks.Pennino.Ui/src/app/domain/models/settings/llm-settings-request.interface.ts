// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

export interface LlmSettingsRequest {
  readonly preset: string;
  readonly baseUrl: string;
  readonly modelName: string;
  readonly apiKey?: string;
}
