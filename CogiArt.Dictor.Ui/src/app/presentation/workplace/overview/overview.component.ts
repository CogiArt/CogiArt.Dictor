// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The start page after sign-in, made to be read at a glance, built from the overview blocks of CogiArt.Common: five cards (drafts
 * waiting for approval, unfinished orders, open questions, letters approved in the last 7 days, whether a writing model is set up),
 * below them the orders of the last 14 days as bars and the drafts written last, each row leading to its draft. While nothing exists
 * yet, a line above names the next step: the AI access, else the first order. The orders and filed letters are the ones the frame
 * keeps loaded; each card shows its own loading, error and retry.
 */
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { kcSessionKind, KcSessionKindValue } from '@cogiart/common/core';
import { LanguageService } from '@cogiart/common/language';
import {
  KcDayBarChartComponent,
  KcOverviewFigureComponent,
  KcOverviewGridComponent,
  KcOverviewHeadComponent,
  KcOverviewListComponent,
  KcOverviewRow,
  KcOverviewTileComponent,
} from '@cogiart/common/overview';
import { OrderFocusService } from '../../../application/orders/order-focus.service';
import { OrderOverviewStore } from '../../../application/orders/order-overview.store';
import { apiErrorKey } from '../../../application/shared/api-error.helper';
import { OrderSubjectPipe } from '../../shared/formats/order-subject.pipe';
import { WritingModelService } from '../../../application/settings/writing-model.service';
import { DRAFTS_URL, FILED_URL, ORDERS_URL, SETTINGS_URL } from '../../../domain/constants/app-paths.constants';
import { SETTINGS_AI_SECTION } from '../../../domain/constants/settings-sections.constants';
import { orderSituationOf } from '../../../domain/helpers/order-situation.helper';
import { approvedRecently, localDayKey, ordersPerDay, recentDrafts, unfinishedOrders } from '../../../domain/helpers/overview.helper';
import { OrderSummary } from '../../../domain/models/orders/order-summary.interface';
import { WritingModel } from '../../../domain/models/settings/writing-model.interface';
import { FORMAT_ICONS } from '../draft-card/format-icons.constants';
import { OVERVIEW_CHART_KEYS, OVERVIEW_ICONS } from './overview.constants';

@Component({
  selector: 'app-overview',
  imports: [
    TranslateModule,
    RouterLink,
    KcOverviewHeadComponent,
    KcOverviewGridComponent,
    KcOverviewTileComponent,
    KcOverviewFigureComponent,
    KcOverviewListComponent,
    KcDayBarChartComponent,
  ],
  templateUrl: './overview.component.html',
  styleUrl: './overview.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OverviewComponent {
  private readonly store = inject(OrderOverviewStore);
  private readonly orderSubject = new OrderSubjectPipe();
  private readonly writingModels = inject(WritingModelService);
  private readonly translate = inject(TranslateService);
  private readonly languageChange = toSignal(this.translate.onLangChange);

  protected readonly language = inject(LanguageService).language;
  protected readonly icons = OVERVIEW_ICONS;
  protected readonly chartKeys = OVERVIEW_CHART_KEYS;
  protected readonly draftsUrl = DRAFTS_URL;
  protected readonly filedUrl = FILED_URL;
  protected readonly settingsUrl = SETTINGS_URL;
  protected readonly aiSection = SETTINGS_AI_SECTION;
  protected readonly ownSettings = kcSessionKind() === KcSessionKindValue.OWN;

  protected readonly orders = this.store.orders;
  protected readonly ordersErrorKey = computed(() => (this.store.orders() === null ? this.store.ordersErrorKey() : null));
  protected readonly filings = this.store.filings;
  protected readonly filingsErrorKey = computed(() => (this.store.filings() === null ? this.store.filingsErrorKey() : null));

  protected readonly model = signal<WritingModel | null>(null);
  protected readonly modelErrorKey = signal<string | null>(null);

  private readonly now = computed(() => {
    this.store.orders();
    this.store.filings();
    return new Date();
  });
  protected readonly todayKey = computed(() => localDayKey(this.now()));
  protected readonly unfinished = computed(() => unfinishedOrders(this.orders() ?? []));
  protected readonly waiting = computed(() => this.unfinished().filter((order) => orderSituationOf(order) === 'release').length);
  protected readonly questions = computed(() => this.unfinished().filter((order) => orderSituationOf(order) === 'question').length);
  protected readonly approved = computed(() => approvedRecently(this.filings() ?? [], this.now()));
  protected readonly days = computed(() => ordersPerDay(this.orders() ?? [], this.now()));
  protected readonly rows = computed<readonly KcOverviewRow[]>(() => {
    this.languageChange();
    return recentDrafts(this.orders() ?? []).map((order) => this.rowOf(order));
  });
  protected readonly nothingYet = computed(
    () => this.orders()?.length === 0 && this.filings()?.length === 0 && this.model() !== null,
  );

  constructor() {
    inject(OrderFocusService).release();
    this.loadModel();
  }

  protected reload(): void {
    this.store.refresh();
  }

  protected reloadAll(): void {
    this.reload();
    this.loadModel();
  }

  protected loadModel(): void {
    this.modelErrorKey.set(null);
    this.writingModels.read().subscribe({
      next: (model) => this.model.set(model),
      error: (error: unknown) => this.modelErrorKey.set(apiErrorKey(error)),
    });
  }

  protected count(value: number): string {
    return new Intl.NumberFormat(this.language()).format(value);
  }

  private rowOf(order: OrderSummary): KcOverviewRow {
    const draft = order.latestDraft!;
    const written = new Date(draft.createdUtc);
    const parts: Intl.DateTimeFormatOptions =
      localDayKey(written) === this.todayKey() ? { hour: '2-digit', minute: '2-digit' } : { day: '2-digit', month: '2-digit' };
    return {
      id: order.id,
      icon: FORMAT_ICONS[draft.format],
      iconLabel: this.translate.instant(`templates.${draft.templateKey}.name`),
      title: this.orderSubject.transform(order.subject, this.translate.instant('owner-text.pasted-label')) || this.translate.instant('drafts.no-subject'),
      time: new Intl.DateTimeFormat(this.language(), parts).format(written),
      path: `${ORDERS_URL}/${order.id}`,
    };
  }
}
