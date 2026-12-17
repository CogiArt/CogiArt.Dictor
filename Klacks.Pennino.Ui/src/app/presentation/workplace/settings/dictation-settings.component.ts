// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Pennino's own tile in the speech section of the settings: how dictation works in Pennino (the microphone puts the recognised text
 * into the field, editable; the owner sends it like a typed order), the switch of the talk mode of this device (holding the space bar
 * in the input bar talks; switching it on asks for the microphone once and stays off when it is refused) and, only inside the desktop
 * shell, the command that opens the Windows privacy settings of the microphone (Windows may block desktop apps from it).
 * @param talkMode - The talk mode of this device is on
 * @param refused - The last switch-on was refused by the microphone
 * @param inShell - The page runs in a window of the desktop shell
 */
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { TranslateModule } from '@ngx-translate/core';
import { SpeechInputPreferencesService } from '@klacks/common/speech';
import { ShellSignalService } from '../../../application/shell/shell-signal.service';

const MICROPHONE_ALLOWED = 'ok';

@Component({
  selector: 'app-dictation-settings',
  imports: [TranslateModule],
  templateUrl: './dictation-settings.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DictationSettingsComponent {
  private readonly preferences = inject(SpeechInputPreferencesService);
  private readonly shell = inject(ShellSignalService);

  readonly talkMode = this.preferences.talkMode;
  readonly refused = signal(false);
  readonly inShell = this.shell.inShellWindow();

  async switchTalkMode(on: boolean): Promise<void> {
    this.refused.set(false);
    const answer = await this.preferences.switchTalkMode(on);
    this.refused.set(on && answer !== MICROPHONE_ALLOWED);
  }

  openWindowsPrivacy(): void {
    this.shell.openMicPrivacy();
  }
}
