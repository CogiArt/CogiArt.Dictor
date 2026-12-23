// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Settings page of Dictor (how it works): the AI section of CogiArt.Common with the card "Settings from another app" before the
 * providers, the connections for external AI tools (MCP) and the section "Sprache" with the speech cards of CogiArt.Common and
 * Dictor's own dictation card. Theme, language, sender details and sign-in security are on the profile page. The page is laid
 * out in the outline of CogiArt.Common: what Dictor alone owns stands under its own name, so theme and language are only pointed to. Opened with the
 * fragment of the speech section (the hint that the local speech service does not answer) or of the card "Settings from another
 * app" (the hint of the window without a model), the page scrolls there.
 */
import { afterNextRender, ChangeDetectionStrategy, Component, DOCUMENT, inject, Injector } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { KcAppLinkSourceCardComponent } from '@cogiart/common/app-link';
import { KcAppSectionsComponent, KcPageTitleComponent, KcSectionHeaderComponent } from '@cogiart/common/frame';
import { KcLlmSettingsSectionComponent } from '@cogiart/common/llm';
import {
  SpeechGlossaryCardComponent,
  SpeechMicrophoneTestCardComponent,
  SpeechSettingsCardComponent,
  SpeechVoiceCardComponent,
} from '@cogiart/common/speech';
import { SETTINGS_APP_LINK_SECTION, SETTINGS_SPEECH_SECTION } from '../../../domain/constants/settings-sections.constants';
import { DictationSettingsComponent } from './dictation-settings.component';
import { McpSettingsComponent } from './mcp-settings.component';

@Component({
  selector: 'app-settings',
  imports: [
    KcAppSectionsComponent,
    TranslateModule,
    KcLlmSettingsSectionComponent,
    KcAppLinkSourceCardComponent,
    KcPageTitleComponent,
    KcSectionHeaderComponent,
    SpeechSettingsCardComponent,
    SpeechGlossaryCardComponent,
    SpeechMicrophoneTestCardComponent,
    SpeechVoiceCardComponent,
    DictationSettingsComponent,
    McpSettingsComponent,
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
