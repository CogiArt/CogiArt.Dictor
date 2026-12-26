// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Dictor's own tile in the speech section of the settings: how dictation works in Dictor (the microphone puts the recognised text
 * into the field, editable; the owner sends it like a typed order) and, only inside the desktop shell, the command that opens the
 * Windows privacy settings of the microphone (Windows may block desktop apps from it). The talk mode is switched with the
 * microphone of the input bar, as in CogiArt.Auditus.
 * @param inShell - The page runs in a window of the desktop shell
 */
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { TranslateModule } from '@ngx-translate/core';
import { KC_FRAME_OUTSIDE, KcSettingsCardComponent } from '@cogiart/common/frame';
import { ShellSignalService } from '../../../application/shell/shell-signal.service';

@Component({
  selector: 'app-dictation-settings',
  imports: [KcSettingsCardComponent, TranslateModule],
  templateUrl: './dictation-settings.component.html',
  styleUrl: './dictation-settings.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DictationSettingsComponent {
  private readonly shell = inject(ShellSignalService);

  readonly inShell = this.shell.inShellWindow();
  /** Inside a frame around several apps no title carries the app's name. */
  protected readonly framed = inject(KC_FRAME_OUTSIDE, { optional: true }) !== null;

  openWindowsPrivacy(): void {
    this.shell.openMicPrivacy();
  }
}
