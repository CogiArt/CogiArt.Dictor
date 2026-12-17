// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Stands in for the speech routes of Klacks.Common (DataSpeechService) in component specs: the status it answers can be set, and each
 * transcription waits on a subject the spec completes (or fails).
 * @param statusValue - What status() answers
 * @param transcriptions - The language, the correction wish and the answer subject of every transcription asked for
 */
import { Observable, of, Subject } from 'rxjs';
import { SpeechStatus, TranscriptionResult } from '@klacks/common/speech';
import { UiLanguage } from '@klacks/common/core';

export const READY_SPEECH: SpeechStatus = { engine: 'LocalStt', ready: true, reason: null, chosenModel: 'Ready' };
export const UNREADY_SPEECH: SpeechStatus = { engine: 'LocalStt', ready: false, reason: 'Unreachable', chosenModel: 'NotNeeded' };

export class FakeSpeechApi {
  statusValue: SpeechStatus = READY_SPEECH;
  readonly transcriptions: { language: UiLanguage; correct: boolean; answer: Subject<TranscriptionResult> }[] = [];

  status(): Observable<SpeechStatus> {
    return of(this.statusValue);
  }

  transcribe(_wav: Blob, language: UiLanguage, correct = false): Observable<TranscriptionResult> {
    const answer = new Subject<TranscriptionResult>();
    this.transcriptions.push({ language, correct, answer });
    return answer;
  }
}
