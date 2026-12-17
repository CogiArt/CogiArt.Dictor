// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The model that writes Pennino's drafts today (the task "writing" of the LLM area, else the default model): whether one is usable,
 * its name, and whether it runs on this computer (a loopback address of a provider that really calls its stored address).
 */
export interface WritingModel {
  readonly configured: boolean;
  readonly modelName: string | null;
  readonly local: boolean;
}
