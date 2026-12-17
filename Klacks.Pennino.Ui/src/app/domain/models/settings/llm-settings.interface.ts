// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { LlmPreset } from './llm-preset.interface';

export interface LlmSettings {
  readonly configured: boolean;
  readonly providerKind: string | null;
  readonly preset: string | null;
  readonly baseUrl: string | null;
  readonly modelName: string | null;
  readonly hasKey: boolean;
  readonly presets: readonly LlmPreset[];
}
