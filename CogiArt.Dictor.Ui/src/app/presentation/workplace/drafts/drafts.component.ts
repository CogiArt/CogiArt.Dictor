// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The first page: the orders that are not released yet, newest first, one note card each with its state and kind as labels, the
 * open question and what there is to do. A card with an open question leads into the conversation /w of its order, every other one
 * to its draft card. An order an external AI tool created carries a badge with the label and the last four characters of the tool's
 * key. In a plain browser one simple input for a new order stands below the cards; in a shell window the input bar is the input.
 */
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { TranslateModule } from '@ngx-translate/core';
import { LanguageService } from '@cogiart/common/language';
import { KcIconNotesComponent, KcNoteCardComponent, KcPageTitleComponent } from '@cogiart/common/frame';
import { OrderOverviewStore } from '../../../application/orders/order-overview.store';
import { ShellSignalService } from '../../../application/shell/shell-signal.service';
import { ORDER_QUERY_PARAMETER, ORDERS_URL, WINDOW_URL } from '../../../domain/constants/app-paths.constants';
import { orderSituationOf } from '../../../domain/helpers/order-situation.helper';
import { OrderSummary } from '../../../domain/models/orders/order-summary.interface';
import { LocalizedDateTimePipe } from '../../shared/formats/localized-date-time.pipe';
import { COMMAND_ICONS } from '../../shared/icon-command/command-icons.constants';
import { IconCommandDirective } from '../../shared/icon-command/icon-command.directive';
import { NewOrderComponent } from '../../shared/new-order/new-order.component';
import { ViaToolBadgeComponent } from '../../shared/via-tool-badge/via-tool-badge.component';
import { ATTENTION_SITUATIONS, SITUATION_LABEL_KEYS, SITUATION_TODO_KEYS } from './draft-situation.constants';

@Component({
  selector: 'app-drafts',
  imports: [
    TranslateModule,
    RouterLink,
    LocalizedDateTimePipe,
    FaIconComponent,
    IconCommandDirective,
    KcIconNotesComponent,
    KcNoteCardComponent,
    KcPageTitleComponent,
    NewOrderComponent,
    ViaToolBadgeComponent,
  ],
  templateUrl: './drafts.component.html',
  styleUrl: './drafts.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DraftsComponent {
  private readonly overview = inject(OrderOverviewStore);

  readonly openIcon = COMMAND_ICONS.open;
  readonly hosted = inject(ShellSignalService).inShellWindow();
  readonly language = inject(LanguageService).language;
  readonly errorKey = this.overview.ordersErrorKey;
  readonly list = computed(
    () =>
      this.overview
        .orders()
        ?.filter((order) => orderSituationOf(order) !== 'released')
        .map((order) => this.entryOf(order)) ?? null,
  );

  private entryOf(order: OrderSummary) {
    const situation = orderSituationOf(order);
    const question = situation === 'question';
    return {
      order,
      labelKey: SITUATION_LABEL_KEYS[situation],
      attention: ATTENTION_SITUATIONS.includes(situation),
      todoKey: SITUATION_TODO_KEYS[situation],
      kindKey: order.latestDraft ? `templates.${order.latestDraft.templateKey}.name` : null,
      link: question ? WINDOW_URL : `${ORDERS_URL}/${order.id}`,
      query: question ? { [ORDER_QUERY_PARAMETER]: order.id } : null,
    };
  }
}
