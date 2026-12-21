// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The label of the microphone command of the order input per phase of the speech input, while the recognition is not ready, and,
 * in the one-line bar, the idle labels of the talk mode switch and of the listening during a spoken answer; the icons per phase and
 * the placeholder of the bar while the talk mode is on.
 */
import { faMicrophone, faSpinner, faStop } from '@fortawesome/free-solid-svg-icons';
import { TestPhase } from '@cogiart/common/speech';

export const MIC_PHASE_LABEL_KEYS: Readonly<Record<TestPhase, string>> = {
  idle: 'window.mic-start',
  starting: 'window.mic-starting',
  recording: 'window.mic-stop',
  sending: 'window.mic-sending',
};

export const MIC_UNAVAILABLE_LABEL_KEY = 'window.mic-unavailable';

export const MicTalkModeLabelKeys = {
  SWITCH_ON: 'window.mic-talk-mode-on',
  SWITCH_OFF: 'window.mic-talk-mode-off',
  LISTENING: 'window.mic-listening',
} as const;

export const TALK_PLACEHOLDER_KEY = 'window.placeholder-talk';

export const MIC_PHASE_ICONS = {
  idle: faMicrophone,
  starting: faSpinner,
  recording: faStop,
  sending: faSpinner,
} as const;
