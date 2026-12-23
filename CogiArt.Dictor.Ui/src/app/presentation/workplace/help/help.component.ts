// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Static help page: what Dictor never does (send), how release and download are bound to the hash, why the preview is not Word,
 * what goes to the model, how the text is written and what a connected external AI tool (MCP) can do. The texts live in the language files (German and English).
 */
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TranslateModule } from '@ngx-translate/core';
import { KcPageTitleComponent, KcSettingsCardComponent } from '@cogiart/common/frame';
import { HELP_TOPICS } from './help-topics.constants';

@Component({
  selector: 'app-help',
  imports: [KcPageTitleComponent, KcSettingsCardComponent, TranslateModule],
  templateUrl: './help.component.html',
  styleUrl: './help.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HelpComponent {
  readonly topics = HELP_TOPICS;
}
