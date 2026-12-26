// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Settings page of Dictor (how it works): the AI section of CogiArt.Common with the card "Settings from another app" before the
 * providers, the connections for external AI tools (MCP) and the section "Sprache" with the speech cards of CogiArt.Common and
 * Dictor's own dictation card. Theme, language, sender details and sign-in security are on the profile page. The page is laid
 * out in the outline of CogiArt.Common: what Dictor alone owns stands under its own name, so theme and language are only pointed to. Opened with the
 * fragment of a section (the hint that the local speech service does not answer, the hint of the window without a model, the
 * house's settings page), the page opens that section and scrolls there. Every section folds. Inside a frame the sections are named
 * for what they hold there, the sender of documents stands here and the access for other programs comes last.
 */
import { ChangeDetectionStrategy, Component, inject, untracked, viewChild } from '@angular/core';
import { TranslateModule } from '@ngx-translate/core';
import { KcAppLinkSourceCardComponent } from '@cogiart/common/app-link';
import { KC_FRAME_OUTSIDE, KcAppSectionsComponent, KcPageTitleComponent, KcSectionHeaderComponent } from '@cogiart/common/frame';
import { KcLlmSettingsSectionComponent } from '@cogiart/common/llm';
import {
  KcSpeechOutageComponent,
  SpeechGlossaryCardComponent,
  SpeechMicrophoneTestCardComponent,
  SpeechSettingsCardComponent,
  SpeechVoiceCardComponent,
} from '@cogiart/common/speech';
import {
  SETTINGS_AI_SECTION,
  SETTINGS_APP_LINK_SECTION,
  SETTINGS_CONNECTIONS_SECTION,
  SETTINGS_SPEECH_SECTION,
} from '../../../domain/constants/settings-sections.constants';
import { scrollToSection } from '../../shared/fragment-scroll/scroll-to-section';
import { DictationSettingsComponent } from './dictation-settings.component';
import { McpSettingsComponent } from './mcp-settings.component';
import { ProfileSettingsComponent } from './profile-settings.component';

@Component({
  selector: 'app-settings',
  imports: [
    KcAppSectionsComponent,
    TranslateModule,
    KcLlmSettingsSectionComponent,
    KcAppLinkSourceCardComponent,
    KcPageTitleComponent,
    KcSectionHeaderComponent,
    KcSpeechOutageComponent,
    SpeechSettingsCardComponent,
    SpeechGlossaryCardComponent,
    SpeechMicrophoneTestCardComponent,
    SpeechVoiceCardComponent,
    DictationSettingsComponent,
    McpSettingsComponent,
    ProfileSettingsComponent,
  ],
  templateUrl: './settings.component.html',
  styleUrl: './settings.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[class.is-framed]': 'framed' },
})
export class SettingsComponent {
  /** Inside a frame around several apps the house's shared page carries the recognition settings and the name list, once. */
  protected readonly framed = inject(KC_FRAME_OUTSIDE, { optional: true }) !== null;
  readonly speechSectionId = SETTINGS_SPEECH_SECTION;

  readonly appLinkSectionId = SETTINGS_APP_LINK_SECTION;

  private readonly aiFold = viewChild<KcSectionHeaderComponent>('aiFold');
  private readonly speechFold = viewChild<KcSectionHeaderComponent>('speechFold');
  private readonly mcp = viewChild(McpSettingsComponent);

  private readonly scrollAgain = scrollToSection(
    [SETTINGS_AI_SECTION, SETTINGS_CONNECTIONS_SECTION, SETTINGS_SPEECH_SECTION, SETTINGS_APP_LINK_SECTION],
    (section) => this.unfold(section),
  );

  onAiLoaded(): void {
    this.scrollAgain();
  }

  /** Opens the section a link leads to; the card of another app lies in the section of the models. */
  private unfold(section: string): void {
    untracked(() => {
      if (section === SETTINGS_CONNECTIONS_SECTION) this.mcp()?.unfold();
      else if (section === SETTINGS_SPEECH_SECTION) this.speechFold()?.unfold();
      else this.aiFold()?.unfold();
    });
  }
}
