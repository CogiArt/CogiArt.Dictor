// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The preview of a Markdown draft, formatted by kc-markdown (nothing in it becomes a link, an image or markup; tags are shown, not
 * run). The formatted view does not show every character, so a text of which it may hide something gets a note; "Show as text" switches to
 * the exact text of the file, which the preview never changes.
 * @param text - The Markdown body of the draft
 */
import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { TranslateModule } from '@ngx-translate/core';
import { KcMarkdownComponent } from '@cogiart/common/markdown';
import { mayHideText } from './formatted-view-loss.helper';

@Component({
  selector: 'app-markdown-preview',
  imports: [KcMarkdownComponent, TranslateModule],
  templateUrl: './markdown-preview.component.html',
  styleUrl: './markdown-preview.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MarkdownPreviewComponent {
  readonly text = input.required<string>();
  readonly raw = signal(false);
  readonly mayHide = computed(() => mayHideText(this.text()));

  toggle(): void {
    this.raw.update((raw) => !raw);
  }
}
