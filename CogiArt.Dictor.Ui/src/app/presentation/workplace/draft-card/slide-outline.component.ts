// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The outline of a PowerPoint draft under its preview: every slide with its number and title, subtitle, bullets (indented by level),
 * the two columns with their headings, the table as a small table, and the speaker notes, which the PDF preview does not show. All
 * text is bound as text, never as HTML.
 * @param slides - The checked slides of the draft
 */
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslateModule } from '@ngx-translate/core';
import { Slide } from '../../../domain/models/orders/slide.interface';

const LINE_FEED = '\n';

@Component({
  selector: 'app-slide-outline',
  imports: [TranslateModule],
  templateUrl: './slide-outline.component.html',
  styleUrl: './slide-outline.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SlideOutlineComponent {
  readonly slides = input.required<readonly Slide[]>();

  noteLines(notes: string): string[] {
    return notes.split(LINE_FEED).filter((line) => line.trim() !== '');
  }
}
