// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { SpeechSettingsOpenerService } from './speech-settings-opener.service';

describe('SpeechSettingsOpenerService', () => {
  afterEach(() => vi.restoreAllMocks());

  it('opens the speech section of the settings and changes nothing else', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    TestBed.inject(SpeechSettingsOpenerService).open();

    expect(navigate).toHaveBeenCalledExactlyOnceWith(['/settings'], { fragment: 'settings-speech' });
  });
});
