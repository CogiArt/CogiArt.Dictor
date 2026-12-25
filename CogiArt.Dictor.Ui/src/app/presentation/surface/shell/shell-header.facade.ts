// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * What the header of the frame shows for the page at hand: the search placeholder and the filter of the drafts or of the filed
 * letters (pages without a list search the drafts), nothing of both on the overview, in settings and profile, and the bell's real events: an open
 * question or a draft that waits to be released. The filter offers only states and kinds that the listed entries have.
 */
import { computed, effect, inject, Injectable, untracked } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { KcFrameFilterOption } from '@cogiart/common/frame';
import { filter, map } from 'rxjs';
import { ListQueryStore } from '../../../application/orders/list-query.store';
import { OrderOverviewStore } from '../../../application/orders/order-overview.store';
import { AppPaths } from '../../../domain/constants/app-paths.constants';
import {
  draftOrders,
  KIND_FILTER_PREFIX,
  SITUATION_FILTER_PREFIX,
  VIA_TOOL_FILTER,
} from '../../../domain/helpers/list-match.helper';
import { orderLinkOf } from '../../../domain/helpers/order-link.helper';
import { orderSituationOf } from '../../../domain/helpers/order-situation.helper';
import { SITUATION_LABEL_KEYS } from '../../workplace/drafts/draft-situation.constants';
import { BELL_LABEL_KEYS, ListPage, LIST_TEXT_KEYS } from './shell-header.constants';

const pathOf = (url: string): string => url.split(/[?#]/)[0].split('/')[1] ?? '';
const listOf = (url: string): ListPage => (pathOf(url) === AppPaths.FILED ? 'filed' : 'drafts');

@Injectable()
export class ShellHeaderFacade {
  private readonly router = inject(Router);
  private readonly overview = inject(OrderOverviewStore);
  private readonly query = inject(ListQueryStore);
  private readonly translate = inject(TranslateService);
  private readonly language = toSignal(this.translate.onLangChange);

  private readonly url = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects),
    ),
    { initialValue: this.router.url },
  );
  private readonly page = computed(() => listOf(this.url()));

  readonly term = this.query.term;
  readonly filterValue = this.query.filter;
  readonly errorKey = this.overview.ordersErrorKey;
  readonly loaded = computed(() => this.overview.orders() !== null);
  readonly hasList = computed(() => ![AppPaths.OVERVIEW, AppPaths.SETTINGS, AppPaths.PROFILE].some((path) => path === pathOf(this.url())));
  readonly searchPlaceholder = computed(() => this.text(LIST_TEXT_KEYS[this.page()].search));
  readonly filterOptions = computed<readonly KcFrameFilterOption[]>(() => {
    const all = { value: '', label: this.text(LIST_TEXT_KEYS[this.page()].all) };
    return [all, ...(this.page() === 'drafts' ? this.draftOptions() : this.filedOptions())];
  });
  readonly events = computed(() =>
    draftOrders(this.overview.orders() ?? [])
      .map((order) => ({ order, situation: orderSituationOf(order) }))
      .flatMap(({ order, situation }) => {
        const labelKey = BELL_LABEL_KEYS[situation];
        return labelKey ? [{ id: order.id, subject: order.subject, labelKey, ...orderLinkOf(order) }] : [];
      }),
  );

  constructor() {
    let shown = this.page();
    this.router.events
      .pipe(
        filter((event) => event instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe((event) => {
        const next = listOf(event.urlAfterRedirects);
        if (next !== shown) this.query.reset();
        shown = next;
      });
    effect(() => {
      const options = this.filterOptions();
      const chosen = untracked(this.query.filter);
      const loaded = this.page() === 'drafts' ? this.overview.orders() : this.overview.filings();
      if (loaded !== null && !options.some((option) => option.value === chosen)) this.query.filter.set('');
    });
  }

  /** Enter in the search field or a chosen filter on a page without a list leads to the list they apply to. */
  showList(): void {
    const path = pathOf(this.url());
    if (path !== AppPaths.DRAFTS && path !== AppPaths.FILED) void this.router.navigate(['/', AppPaths.DRAFTS]);
  }

  choose(value: string): void {
    this.query.filter.set(value);
    this.showList();
  }

  private draftOptions(): KcFrameFilterOption[] {
    const orders = draftOrders(this.overview.orders() ?? []);
    const situations = [...new Set(orders.map(orderSituationOf))].flatMap((situation) => {
      const key = SITUATION_LABEL_KEYS[situation];
      return key ? [{ value: `${SITUATION_FILTER_PREFIX}${situation}`, label: this.text(key) }] : [];
    });
    const kinds = this.kindOptions(orders.flatMap((order) => (order.latestDraft ? [order.latestDraft.templateKey] : [])));
    const tool = orders.some((order) => order.viaTool !== null) ? [{ value: VIA_TOOL_FILTER, label: this.text('list.via-tool') }] : [];
    return [...situations, ...kinds, ...tool];
  }

  private filedOptions(): KcFrameFilterOption[] {
    return this.kindOptions((this.overview.filings() ?? []).map((filing) => filing.templateKey));
  }

  private kindOptions(templateKeys: readonly string[]): KcFrameFilterOption[] {
    return [...new Set(templateKeys)].map((key) => ({ value: `${KIND_FILTER_PREFIX}${key}`, label: this.text(`templates.${key}.name`) }));
  }

  private text(key: string): string {
    this.language();
    return this.translate.instant(key);
  }
}
