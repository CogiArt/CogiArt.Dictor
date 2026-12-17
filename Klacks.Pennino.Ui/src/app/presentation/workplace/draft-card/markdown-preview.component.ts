// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The preview of a Markdown draft: its blocks (headings, paragraphs, lists, quotes, code, tables) rendered as plain text through
 * Angular bindings, never as HTML, so links are not clickable and tags are shown, not run. "Show as text" switches to the exact
 * text of the file.
 * @param text - The Markdown body of the draft
 */
import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { TranslateModule } from '@ngx-translate/core';
import { markdownBlocks } from '../../../domain/helpers/markdown-blocks.helper';

@Component({
  selector: 'app-markdown-preview',
  imports: [TranslateModule],
  templateUrl: './markdown-preview.component.html',
  styleUrl: './markdown-preview.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MarkdownPreviewComponent {
  readonly text = input.required<string>();
  readonly raw = signal(false);
  readonly blocks = computed(() => markdownBlocks(this.text()));

  toggle(): void {
    this.raw.update((raw) => !raw);
  }
}
