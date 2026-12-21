// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Settings: the owner's own details (section "My details"), then the section "AI models" with the LLM cards of CogiArt.Common
 * (providers with their keys, which are never shown again, models, the model per task - writing and speech post-processing - and the log
 * of the model update), then the card "External AI tools (MCP)" (keys for tools, how to connect them), the section "Anmeldung und
 * Sicherheit" (password, authenticator, sign-in log), then the colour theme and the
 * UI language (the appearance card of CogiArt.Common: eight themes, German and English, stored on the server), and the section
 * "Sprache" with the speech tiles of CogiArt.Common like Auditus' settings (speech recognition, name list, microphone test, voice)
 * and Dictor's own dictation tile (how dictation works, Windows microphone settings in the shell). Opened with the fragment of the
 * speech section (the hint that the local speech service does not answer), the page scrolls that section into view.
 */
import { afterNextRender, ChangeDetectionStrategy, Component, DOCUMENT, inject, Injector } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { AppearanceCardComponent } from '@cogiart/common/appearance/card';
import { KcLlmSettingsSectionComponent } from '@cogiart/common/llm';
import {
  SpeechGlossaryCardComponent,
  SpeechMicrophoneTestCardComponent,
  SpeechSettingsCardComponent,
  SpeechVoiceCardComponent,
} from '@cogiart/common/speech';
import { SETTINGS_SPEECH_SECTION } from '../../../domain/constants/settings-sections.constants';
import { DictationSettingsComponent } from './dictation-settings.component';
import { McpSettingsComponent } from './mcp-settings.component';
import { ProfileSettingsComponent } from './profile-settings.component';
import { SecuritySettingsComponent } from './security-settings.component';

@Component({
  selector: 'app-settings',
  imports: [
    TranslateModule,
    ProfileSettingsComponent,
    KcLlmSettingsSectionComponent,
    AppearanceCardComponent,
    SpeechSettingsCardComponent,
    SpeechGlossaryCardComponent,
    SpeechMicrophoneTestCardComponent,
    SpeechVoiceCardComponent,
    DictationSettingsComponent,
    McpSettingsComponent,
    SecuritySettingsComponent,
  ],
  templateUrl: './settings.component.html',
  styleUrl: './settings.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SettingsComponent {
  readonly speechSectionId = SETTINGS_SPEECH_SECTION;

  private readonly document = inject(DOCUMENT);
  private readonly injector = inject(Injector);

  constructor() {
    inject(ActivatedRoute)
      .fragment.pipe(takeUntilDestroyed())
      .subscribe((fragment) => {
        if (fragment === SETTINGS_SPEECH_SECTION) afterNextRender(() => this.showSpeechSection(), { injector: this.injector });
      });
  }

  private showSpeechSection(): void {
    this.document.getElementById(SETTINGS_SPEECH_SECTION)?.scrollIntoView({ block: 'start' });
  }
}
