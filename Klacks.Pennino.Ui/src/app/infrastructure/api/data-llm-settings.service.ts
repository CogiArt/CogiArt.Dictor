// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * HTTP calls of the model settings: read (never with the key), save, delete and the one tiny test call.
 */
import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiRoutes } from '../../domain/constants/api-routes.constants';
import { LlmSettingsRequest } from '../../domain/models/settings/llm-settings-request.interface';
import { LlmSettings } from '../../domain/models/settings/llm-settings.interface';
import { LlmTestResult } from '../../domain/models/settings/llm-test-result.interface';

@Injectable({ providedIn: 'root' })
export class DataLlmSettingsService {
  private readonly http = inject(HttpClient);

  get(): Observable<LlmSettings> {
    return this.http.get<LlmSettings>(ApiRoutes.SETTINGS_LLM);
  }

  save(body: LlmSettingsRequest): Observable<LlmSettings> {
    return this.http.put<LlmSettings>(ApiRoutes.SETTINGS_LLM, body);
  }

  remove(): Observable<LlmSettings> {
    return this.http.delete<LlmSettings>(ApiRoutes.SETTINGS_LLM);
  }

  test(): Observable<LlmTestResult> {
    return this.http.post<LlmTestResult>(ApiRoutes.SETTINGS_LLM_TEST, null);
  }
}
