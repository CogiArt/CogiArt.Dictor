// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Page service of the model settings: read, save, delete and test. The key is never read back; saving without a typed key keeps
 * the stored one (as long as scheme, host and port stay), and removeKey sends an empty key, which deletes it.
 */
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { LlmSettingsRequest } from '../../domain/models/settings/llm-settings-request.interface';
import { LlmSettings } from '../../domain/models/settings/llm-settings.interface';
import { LlmTestResult } from '../../domain/models/settings/llm-test-result.interface';
import { DataLlmSettingsService } from '../../infrastructure/api/data-llm-settings.service';

@Injectable({ providedIn: 'root' })
export class LlmSettingsService {
  private readonly api = inject(DataLlmSettingsService);

  get(): Observable<LlmSettings> {
    return this.api.get();
  }

  save(request: LlmSettingsRequest): Observable<LlmSettings> {
    return this.api.save(request);
  }

  removeKey(request: Omit<LlmSettingsRequest, 'apiKey'>): Observable<LlmSettings> {
    return this.api.save({ ...request, apiKey: '' });
  }

  remove(): Observable<LlmSettings> {
    return this.api.remove();
  }

  test(): Observable<LlmTestResult> {
    return this.api.test();
  }
}
