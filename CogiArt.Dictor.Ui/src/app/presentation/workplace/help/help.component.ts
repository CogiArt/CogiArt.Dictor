// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Static help page: what Dictor never does (send), how release and download are bound to the hash, why the preview is not Word,
 * what goes to the model, how the text is written and what a connected external AI tool (MCP) can do. The texts live in the language files; on a
 * server install some of them are replaced by their server text.
 */
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { TranslateModule } from '@ngx-translate/core';
import { KcPageTitleComponent, KcSettingsCardComponent } from '@cogiart/common/frame';
import { SessionService } from '../../../application/session/session.service';
import { HELP_TOPICS, SERVER_HELP_TEXT_KEYS } from './help-topics.constants';

@Component({
  selector: 'app-help',
  imports: [KcPageTitleComponent, KcSettingsCardComponent, TranslateModule],
  templateUrl: './help.component.html',
  styleUrl: './help.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HelpComponent {
  private readonly serverMode = inject(SessionService).serverMode;
  readonly topics = computed(() =>
    this.serverMode()
      ? HELP_TOPICS.map((topic) => ({ ...topic, textKeys: topic.textKeys.map((key) => SERVER_HELP_TEXT_KEYS[key] ?? key) }))
      : HELP_TOPICS,
  );
}
