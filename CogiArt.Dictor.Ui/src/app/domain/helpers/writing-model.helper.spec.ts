// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { LlmModel, LlmProvider, LlmTask } from '@cogiart/common/llm';
import { NO_WRITING_MODEL, writingModelOf } from './writing-model.helper';

const task = (effectiveModelId: string | null, effectiveModelName: string | null = effectiveModelId): LlmTask => ({
  taskKey: 'writing',
  labelKey: 'settings.ai.task.writing',
  modelId: null,
  effectiveModelId,
  effectiveModelName,
  fastModelRecommended: false,
  fallbackToDefault: true,
});

const model = (modelId: string, providerId: string): LlmModel => ({
  id: `id-${modelId}`,
  modelId,
  modelName: modelId,
  apiModelId: modelId,
  providerId,
  isEnabled: true,
  isDefault: true,
});

const provider = (providerId: string, baseUrl: string): LlmProvider => ({
  providerId,
  providerName: providerId,
  baseUrl,
  apiVersion: 'v1',
  priority: 50,
  requiresApiKey: false,
  hasApiKey: false,
  keyUnreadable: false,
  isShared: false,
  isEnabled: true,
});

describe('writingModelOf', () => {
  it('is no model when the writing task has no effective model', () => {
    expect(writingModelOf([task(null)], [], [])).toEqual(NO_WRITING_MODEL);
    expect(writingModelOf([], [], [])).toEqual(NO_WRITING_MODEL);
  });

  it('names the effective model of a cloud provider, which is never local', () => {
    const result = writingModelOf([task('deepseek-chat', 'DeepSeek Chat')], [model('deepseek-chat', 'deepseek')], [
      provider('deepseek', 'http://localhost:9/'),
    ]);

    expect(result).toEqual({ configured: true, modelName: 'DeepSeek Chat', local: false });
  });

  it('counts a model on a loopback address as local and one in the own network as not', () => {
    const models = [model('ollama-qwen3', 'ollama')];

    expect(writingModelOf([task('ollama-qwen3')], models, [provider('ollama', 'http://127.0.0.1:11434/v1/')]).local).toBe(true);
    expect(writingModelOf([task('ollama-qwen3')], models, [provider('ollama', 'http://192.168.1.20:11434/v1/')]).local).toBe(false);
  });

  it('never counts a model as local that a local model service passes on to the cloud', () => {
    const providers = [provider('ollama', 'http://127.0.0.1:11434/v1/')];
    const localOf = (apiModelId: string): boolean =>
      writingModelOf([task('chosen')], [{ ...model('chosen', 'ollama'), apiModelId }], providers).local;

    expect(['gpt-oss:120b-cloud', 'qwen3-coder:480b-Cloud ', 'kimi:cloud'].map(localOf)).toEqual([false, false, false]);
    expect(localOf('cloud-writer:7b')).toBe(true);
  });
});
