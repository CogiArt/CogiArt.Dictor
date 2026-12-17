// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { ShellSignalService } from '../shell/shell-signal.service';
import { SpeechSettingsOpenerService } from './speech-settings-opener.service';

describe('SpeechSettingsOpenerService', () => {
  let url: string;
  let inShell: boolean;
  let navigate: ReturnType<typeof vi.fn>;
  let openSettings: ReturnType<typeof vi.fn>;

  const open = (): void => {
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'url', 'get').mockReturnValue(url);
    navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true) as unknown as ReturnType<typeof vi.fn>;
    TestBed.inject(SpeechSettingsOpenerService).open();
  };

  beforeEach(() => {
    url = '/w';
    inShell = false;
    openSettings = vi.fn();
    TestBed.configureTestingModule({
      providers: [{ provide: ShellSignalService, useValue: { inShellWindow: () => inShell, openSettings } }],
    });
  });

  afterEach(() => vi.restoreAllMocks());

  it('sends the gear signal from the bar loaded by the shell, which has no IPC', () => {
    url = '/bar?shell=1';
    inShell = true;

    open();

    expect(openSettings).toHaveBeenCalledTimes(1);
    expect(navigate).not.toHaveBeenCalled();
  });

  it('opens the speech section of the settings from the answer window, also inside the shell', () => {
    inShell = true;

    open();

    expect(openSettings).not.toHaveBeenCalled();
    expect(navigate).toHaveBeenCalledWith(['/settings'], { fragment: 'settings-speech' });
  });

  it('opens the speech section from the bar in a plain browser, where the signal would end on the start page', () => {
    url = '/bar';

    open();

    expect(openSettings).not.toHaveBeenCalled();
    expect(navigate).toHaveBeenCalledWith(['/settings'], { fragment: 'settings-speech' });
  });
});
