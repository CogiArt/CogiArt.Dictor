// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The label of the microphone command of the order input per phase of the speech input, and while the recognition is not ready.
 */
import { TestPhase } from '@klacks/common/speech';

export const MIC_PHASE_LABEL_KEYS: Readonly<Record<TestPhase, string>> = {
  idle: 'window.mic-start',
  starting: 'window.mic-starting',
  recording: 'window.mic-stop',
  sending: 'window.mic-sending',
};

export const MIC_UNAVAILABLE_LABEL_KEY = 'window.mic-unavailable';
