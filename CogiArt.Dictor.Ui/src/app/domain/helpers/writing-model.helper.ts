// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Finds the model that writes Dictor's drafts from the lists of the LLM area: the effective model of the task "writing" (the API
 * already applies the default model and leaves out a model that cannot answer), its name, and whether its provider's address is a
 * loopback address. A named cloud provider (OpenAI, Anthropic, Google, Mistral, DeepSeek) never counts as local, because its client
 * does not call the stored address as such.
 * @param tasks - The declared tasks with their effective models
 * @param models - The stored models
 * @param providers - The stored providers
 */
import { LlmModel, LlmProvider, LlmTask } from '@cogiart/common/llm';
import { LOCAL_HOSTS } from '../constants/local-hosts.constants';
import { WRITING_TASK_KEY } from '../constants/llm-tasks.constants';
import { WritingModel } from '../models/settings/writing-model.interface';

const NAMED_CLOUD_PROVIDERS: readonly string[] = ['openai', 'anthropic', 'google', 'mistral', 'deepseek'];

export const NO_WRITING_MODEL: WritingModel = { configured: false, modelName: null, local: false };

function isLoopback(baseUrl: string | null): boolean {
  if (baseUrl === null) return false;
  try {
    return LOCAL_HOSTS.includes(new URL(baseUrl).hostname);
  } catch {
    return false;
  }
}

export function writingModelOf(
  tasks: readonly LlmTask[],
  models: readonly LlmModel[],
  providers: readonly LlmProvider[],
): WritingModel {
  const task = tasks.find((candidate) => candidate.taskKey === WRITING_TASK_KEY);
  if (!task?.effectiveModelId) return NO_WRITING_MODEL;
  const model = models.find((candidate) => candidate.modelId === task.effectiveModelId);
  const provider = providers.find((candidate) => candidate.providerId === model?.providerId);
  const local = provider !== undefined && !NAMED_CLOUD_PROVIDERS.includes(provider.providerId) && isLoopback(provider.baseUrl);
  return { configured: true, modelName: task.effectiveModelName ?? model?.apiModelId ?? null, local };
}
