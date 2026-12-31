// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The words of one conversation line as plain text; pasted text in them stands as a labelled block without its marks.
 * @param text - The stored text of the message
 */
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslateModule } from '@ngx-translate/core';
import { splitPastedText } from '../../../domain/helpers/pasted-text.helper';

@Component({
  selector: 'app-owner-text',
  imports: [TranslateModule],
  templateUrl: './owner-text.component.html',
  styleUrl: './owner-text.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OwnerTextComponent {
  readonly text = input.required<string>();
  protected readonly parts = computed(() => splitPastedText(this.text()));
}
