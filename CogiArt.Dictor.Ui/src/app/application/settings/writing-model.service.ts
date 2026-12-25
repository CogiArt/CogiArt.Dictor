// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Reads which model writes Dictor's drafts, from the LLM area of CogiArt.Common (tasks, models and providers in one go). The
 * order input and the privacy line of the answer window use get(), where any failure reads as "no model"; the overview uses
 * read() and shows the failure.
 */
import { inject, Injectable } from '@angular/core';
import { DataLlmSettingsService } from '@cogiart/common/llm';
import { catchError, forkJoin, map, Observable, of } from 'rxjs';
import { NO_WRITING_MODEL, writingModelOf } from '../../domain/helpers/writing-model.helper';
import { WritingModel } from '../../domain/models/settings/writing-model.interface';

@Injectable({ providedIn: 'root' })
export class WritingModelService {
  private readonly api = inject(DataLlmSettingsService);

  /** Fails when the lists cannot be read. */
  read(): Observable<WritingModel> {
    return forkJoin([this.api.tasks(), this.api.models(), this.api.providers()]).pipe(
      map(([tasks, models, providers]) => writingModelOf(tasks, models, providers)),
    );
  }

  get(): Observable<WritingModel> {
    return this.read().pipe(catchError(() => of(NO_WRITING_MODEL)));
  }
}
