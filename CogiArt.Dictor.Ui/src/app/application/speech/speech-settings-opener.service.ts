// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Opens Dictor's speech settings for the hint of CogiArt.Common that the local speech service does not answer
 * (KC_SPEECH_SETTINGS_OPENER, provided at the root for the answer window /w and every other page): it navigates to /settings with the
 * speech section as fragment, where the owner may choose another model; it never changes a setting. The input bar provides its own
 * opener (inside the shell the bar is a remote page without IPC and sends its gear signal) and uses this one only in a plain browser.
 */
import { inject, Injectable } from '@angular/core';
import { Router } from '@angular/router';
import { SETTINGS_URL } from '../../domain/constants/app-paths.constants';
import { SETTINGS_SPEECH_SECTION } from '../../domain/constants/settings-sections.constants';

@Injectable({ providedIn: 'root' })
export class SpeechSettingsOpenerService {
  private readonly router = inject(Router);

  open(): void {
    void this.router.navigate([SETTINGS_URL], { fragment: SETTINGS_SPEECH_SECTION });
  }
}
