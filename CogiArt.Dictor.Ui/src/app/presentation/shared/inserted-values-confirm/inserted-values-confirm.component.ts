// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The one question before a revision of a draft that holds values the owner typed in for placeholders: those values then go to the
 * AI model. Shown by the draft card, the answer window and the input bar; "revise anyway" sends the revision with the owner's consent,
 * cancel drops it.
 * @param busy - A request runs; both commands are disabled
 * @param layout - box: a warning box under a card or in the window; bar: one line in the input bar (the full question as tooltip)
 * @param confirmed - The owner wants to revise anyway
 * @param cancelled - The owner does not want to revise
 */
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { KcRefuseHeldKeyDirective } from '@cogiart/common/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { TranslateModule } from '@ngx-translate/core';
import { COMMAND_ICONS } from '../icon-command/command-icons.constants';
import { IconCommandDirective } from '../icon-command/icon-command.directive';

@Component({
  selector: 'app-inserted-values-confirm',
  imports: [KcRefuseHeldKeyDirective, TranslateModule, FaIconComponent, IconCommandDirective],
  templateUrl: './inserted-values-confirm.component.html',
  styleUrl: './inserted-values-confirm.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[class.layout-bar]': "layout() === 'bar'" },
})
export class InsertedValuesConfirmComponent {
  readonly busy = input(false);
  readonly layout = input<'box' | 'bar'>('box');
  readonly confirmed = output<void>();
  readonly cancelled = output<void>();
  readonly icons = COMMAND_ICONS;
}
