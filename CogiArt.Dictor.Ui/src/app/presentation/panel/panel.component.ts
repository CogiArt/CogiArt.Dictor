// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The chat panel /panel (its own frameless shell window docked to the input bar, as wide as the bar, above it in the lower half of the
 * screen and below it in the upper half; the shell places it). It sits on the shared panel frame of CogiArt.Common (kc-panel-frame, role
 * write): a rounded card with the head "Dictor" (role icon and name), the bin (a new conversation: the visible history is hidden
 * and the bar forgets its current order, so the next text starts a new order; nothing is deleted, the orders stay under "Alle Aufträge")
 * and the cross (closes the panel, like Escape), and a scroll area that keeps the newest entry at the bottom. In it, the conversation,
 * newest at the bottom: the owner's messages on the right, Dictor's questions on the left, each drawn by the shared kc-chat-line (a person
 * or Dictor's symbol, date and time in the UI language), and after each order's messages its
 * latest draft as a compact card (open the full page in the normal window, release, download, fill in names). There is no input here;
 * the owner types in the bar. The panel shows every order the bar or another window created or continued since it was loaded or cleared
 * (channel 'dictor'), moving the order just touched to the bottom; started by the shell with the query parameter "order" it begins with
 * that order. Escape closes the panel from anywhere on the page; an Escape inside the frame is the frame's own and closes once. The page
 * background is transparent so that only the rounded card shows. In the chat window of a frame it starts with the newest order
 * of the server, closes that window, and has an order opened in the frame's main window.
 */
import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, ElementRef, inject, OnInit, signal } from '@angular/core';
import { BackgroundRequestsService } from '../../application/shared/background-requests.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { KcBarRole, KcChatLineComponent, KcPanelFrameComponent } from '@cogiart/common/bar';
import { LanguageService } from '@cogiart/common/language';
import { KC_FRAME_OUTSIDE } from '@cogiart/common/frame/outside';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faPaperclip } from '@fortawesome/free-solid-svg-icons';
import { TranslateModule } from '@ngx-translate/core';
import { distinctUntilChanged, map } from 'rxjs';
import { OrderPostingService } from '../../application/orders/order-posting.service';
import { OrdersService } from '../../application/orders/orders.service';
import { ConversationChannelService } from '../../application/panel/conversation-channel.service';
import { apiErrorKey } from '../../application/shared/api-error.helper';
import { ShellSignalService } from '../../application/shell/shell-signal.service';
import { ORDER_QUERY_PARAMETER, ORDERS_URL } from '../../domain/constants/app-paths.constants';
import { OrderDetail } from '../../domain/models/orders/order-detail.interface';
import { LocalizedDateTimePipe } from '../shared/formats/localized-date-time.pipe';
import { ViaToolBadgeComponent } from '../shared/via-tool-badge/via-tool-badge.component';
import { DraftCardComponent } from '../workplace/draft-card/draft-card.component';
import { OwnerTextComponent } from '../shared/owner-text/owner-text.component';

const PANEL_PAGE_CLASS = 'dictor-panel-page';
const ESCAPE_KEY = 'Escape';

@Component({
  selector: 'app-panel',
  imports: [OwnerTextComponent, TranslateModule, FaIconComponent, KcPanelFrameComponent, KcChatLineComponent, LocalizedDateTimePipe, ViaToolBadgeComponent, DraftCardComponent],
  templateUrl: './panel.component.html',
  styleUrl: './panel.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(document:keydown)': 'onKeydown($event)',
  },
})
export class PanelComponent implements OnInit {
  private readonly orders = inject(OrdersService);
  private readonly posting = inject(OrderPostingService);
  private readonly background = inject(BackgroundRequestsService);
  private readonly conversation = inject(ConversationChannelService);
  private readonly shell = inject(ShellSignalService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly document = inject(DOCUMENT);
  private readonly destroyRef = inject(DestroyRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  private readonly chat = inject(KC_FRAME_OUTSIDE, { optional: true })?.chat;
  readonly role = KcBarRole.WRITE;
  readonly attachIcon = faPaperclip;
  readonly language = inject(LanguageService).language;

  readonly entries = signal<readonly OrderDetail[]>([]);
  readonly revisions = signal<Readonly<Record<string, number>>>({});
  readonly errorKey = signal<string | null>(null);
  /** The order whose conversation the owner is asked about before it is deleted. */
  readonly asking = signal<string | null>(null);
  readonly empty = computed(() => this.entries().length === 0);

  private generation = 0;

  constructor() {
    const root = this.document.documentElement;
    root.classList.add(PANEL_PAGE_CLASS);
    this.destroyRef.onDestroy(() => root.classList.remove(PANEL_PAGE_CLASS));
  }

  ngOnInit(): void {
    // The window around can ask for another order while the panel is open.
    this.route.queryParamMap
      .pipe(map((parameters) => parameters.get(ORDER_QUERY_PARAMETER)), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe((orderId) => {
        if (!orderId) return;
        // A chosen order stands alone, not below what was shown before.
        this.reset();
        this.load(orderId, true);
      });
    if (this.chat && !this.route.snapshot.queryParamMap.get(ORDER_QUERY_PARAMETER)) this.background.run(() => this.loadNewest());
    this.posting.touchedElsewhere.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((orderId) => {
      const chosen = this.route.snapshot.queryParamMap.get(ORDER_QUERY_PARAMETER);
      if (this.chat && chosen && chosen !== orderId) this.forgetChosen();
      this.background.run(() => this.load(orderId, true));
    });
  }

  clear(): void {
    this.reset();
    this.conversation.startNew();
    if (this.chat) this.forgetChosen();
  }

  private reset(): void {
    this.generation++;
    this.entries.set([]);
    this.revisions.set({});
    this.errorKey.set(null);
  }

  /** Without this the same order could not be chosen a second time. */
  private forgetChosen(): void {
    void this.router.navigate([], { queryParams: { [ORDER_QUERY_PARAMETER]: null }, queryParamsHandling: 'merge' });
  }

  close(): void {
    this.conversation.reportClosed();
    if (this.chat) this.chat.close();
    else this.shell.closePanel();
  }

  open(orderId: string): void {
    if (this.chat) this.chat.open('order', orderId);
    else if (this.shell.inShellWindow()) this.shell.openOrderInWindow(orderId);
    else void this.router.navigate([ORDERS_URL, orderId]);
  }

  reload(orderId: string): void {
    this.load(orderId, false);
  }

  deleteConversation(order: OrderDetail): void {
    this.asking.set(null);
    this.errorKey.set(null);
    this.orders.deleteConversation(order.id).subscribe({
      next: () => {
        // An order without any draft is gone with its conversation.
        if (order.drafts.length === 0) this.entries.update((list) => list.filter((entry) => entry.id !== order.id));
        else this.reload(order.id);
      },
      error: (error: unknown) => this.errorKey.set(apiErrorKey(error)),
    });
  }

  onKeydown(event: KeyboardEvent): void {
    if (event.key !== ESCAPE_KEY) return;
    event.preventDefault();
    if (event.target instanceof Node && this.host.querySelector('kc-panel-frame')?.contains(event.target)) return;
    this.close();
  }

  private load(orderId: string, toBottom: boolean): void {
    const generation = this.generation;
    this.orders.get(orderId).subscribe({
      next: (order) => {
        if (generation !== this.generation) return;
        this.errorKey.set(null);
        this.entries.update((list) => this.placed(list, order, toBottom));
        this.revisions.update((revisions) => ({ ...revisions, [order.id]: (revisions[order.id] ?? 0) + 1 }));
      },
      error: (error: unknown) => {
        if (generation === this.generation) this.errorKey.set(apiErrorKey(error));
      },
    });
  }

  /** A chat window opened anew starts with the newest order the server knows. */
  private loadNewest(): void {
    const generation = this.generation;
    this.orders.list().subscribe({
      next: (orders) => {
        const newest = orders.reduce<(typeof orders)[number] | null>((found, order) => (found === null || order.createdUtc > found.createdUtc ? order : found), null);
        if (newest !== null && generation === this.generation && this.empty()) this.load(newest.id, true);
      },
      error: (error: unknown) => this.errorKey.set(apiErrorKey(error)),
    });
  }

  private placed(list: readonly OrderDetail[], order: OrderDetail, toBottom: boolean): readonly OrderDetail[] {
    const index = list.findIndex((entry) => entry.id === order.id);
    if (index >= 0 && !toBottom) return list.map((entry) => (entry.id === order.id ? order : entry));
    return [...list.filter((entry) => entry.id !== order.id), order];
  }
}
