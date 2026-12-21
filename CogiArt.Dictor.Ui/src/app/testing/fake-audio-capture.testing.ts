// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Stands in for the microphone of CogiArt.Common (AudioCaptureService) in component specs: a recording always starts and its stop gives
 * one second of a quiet tone, so the speech input can run its whole round without a real microphone.
 */
import { signal } from '@angular/core';

const SAMPLE_RATE = 16000;
const TONE_LEVEL = 0.2;

export const fakeAudioCapture = () => ({
  muted: signal(false),
  start: vi.fn(() => Promise.resolve('started')),
  stop: vi.fn(() => ({ samples: new Float32Array(SAMPLE_RATE).fill(TONE_LEVEL), sampleRate: SAMPLE_RATE })),
  release: vi.fn(),
});
