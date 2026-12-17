// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Opens Pennino's speech settings for the hint of Klacks.Common that the local speech service does not answer
 * (KC_SPEECH_SETTINGS_OPENER). It only opens the page where the owner may choose another model; it never changes a setting. In the
 * input bar loaded by the desktop shell the bar is a remote page without IPC, so it sends the gear signal of the bar (the shell opens
 * the settings page in the answer window above the bar, at its top); everywhere else (the answer window /w, a page in a plain
 * browser, also the bar opened in a browser) it navigates to /settings with the speech section as fragment.
 */
import { inject, Injectable } from '@angular/core';
import { PRIMARY_OUTLET, Router } from '@angular/router';
import { BAR_URL, SETTINGS_URL } from '../../domain/constants/app-paths.constants';
import { SETTINGS_SPEECH_SECTION } from '../../domain/constants/settings-sections.constants';
import { ShellSignalService } from '../shell/shell-signal.service';

@Injectable({ providedIn: 'root' })
export class SpeechSettingsOpenerService {
  private readonly router = inject(Router);
  private readonly shell = inject(ShellSignalService);

  open(): void {
    if (this.inBar() && this.shell.inShellWindow()) {
      this.shell.openSettings();
      return;
    }
    void this.router.navigate([SETTINGS_URL], { fragment: SETTINGS_SPEECH_SECTION });
  }

  private inBar(): boolean {
    const path = this.router.parseUrl(this.router.url).root.children[PRIMARY_OUTLET]?.segments[0]?.path ?? '';
    return `/${path}` === BAR_URL;
  }
}
