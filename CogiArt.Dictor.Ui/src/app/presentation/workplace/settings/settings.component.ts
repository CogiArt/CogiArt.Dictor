// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Settings: the owner's own details (section "My details"), then the section "AI models" with the LLM cards of CogiArt.Common
 * (providers with their keys, which are never shown again, models, the model per task - writing and speech post-processing - and the log
 * of the model update), then the card "External AI tools (MCP)" (keys for tools, how to connect them), the section "Anmeldung und
 * Sicherheit" (password, authenticator, sign-in log), then the colour theme and the
 * UI language (the appearance card of CogiArt.Common: eight themes, German and English, stored on the server), and the section
 * "Sprache" with the speech tiles of CogiArt.Common like Auditus' settings (speech recognition, name list, microphone test, voice)
 * and Dictor's own dictation tile (how dictation works, Windows microphone settings in the shell). Opened with the fragment of the
 * speech section (the hint that the local speech service does not answer) or of the card "Settings from another app" (the hint of
 * the window without a model), the page scrolls there.
 * The AI section holds that card of CogiArt.Common (link to the app that keeps the AI providers); while no provider is entered it
 * stands first and is recommended (AiSourceRecommendedDirective).
 */
import { afterNextRender, ChangeDetectionStrategy, Component, DOCUMENT, inject, Injector } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { KcAppLinkSourceCardComponent } from '@cogiart/common/app-link';
import { AppearanceCardComponent } from '@cogiart/common/appearance/card';
import { KcLlmSettingsSectionComponent } from '@cogiart/common/llm';
import {
  SpeechGlossaryCardComponent,
  SpeechMicrophoneTestCardComponent,
  SpeechSettingsCardComponent,
  SpeechVoiceCardComponent,
} from '@cogiart/common/speech';
import { SETTINGS_APP_LINK_SECTION, SETTINGS_SPEECH_SECTION } from '../../../domain/constants/settings-sections.constants';
import { AiSourceRecommendedDirective } from './ai-source-recommended.directive';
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
    KcAppLinkSourceCardComponent,
    AiSourceRecommendedDirective,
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

  readonly appLinkSectionId = SETTINGS_APP_LINK_SECTION;

  private fragment: string | null = null;
  private readonly document = inject(DOCUMENT);
  private readonly injector = inject(Injector);

  constructor() {
    inject(ActivatedRoute)
      .fragment.pipe(takeUntilDestroyed())
      .subscribe((fragment) => {
        this.fragment = fragment;
        if (fragment === SETTINGS_SPEECH_SECTION || fragment === SETTINGS_APP_LINK_SECTION) {
          afterNextRender(() => this.show(fragment), { injector: this.injector });
        }
      });
  }

  onAiLoaded(): void {
    if (this.fragment === SETTINGS_APP_LINK_SECTION) {
      afterNextRender(() => this.show(SETTINGS_APP_LINK_SECTION), { injector: this.injector });
    }
  }

  private show(sectionId: string): void {
    this.document.getElementById(sectionId)?.scrollIntoView({ block: 'start' });
  }
}
