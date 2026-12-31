// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The answer window /w (about 420 px wide, outside the navigation chrome): the conversation of the current order (the owner's
 * messages and Dictor's questions, each drawn by the shared kc-chat-line with date and time in the UI language) and its draft card. It has no field of its own: the input bar is the only input, the window of
 * the client or, in a plain browser, the bar in the bar dock, and the draft card takes a revision itself. A line names where the
 * text and the text of attachments go (the model of the task "writing" of the LLM area, or nowhere without one; "on your PC" only
 * for a loopback address of a provider that calls its stored address). Files attached to an owner message are named under it (marked
 * when their text was cut at Dictor's limit). An order created or continued in another window of the same origin (the input bar
 * /bar) is picked up through the channel 'dictor'; the bar in the dock of this document tells through DockedBarService. The current
 * order lives in the query parameter "order"; opened without one, the window shows the newest order that is not released yet (the
 * latest draft or question), or the greeting when there is none. In a plain browser the window tells the docked bar which order it
 * shows (OrderFocusService), so the next text belongs to it. Dictor's voice (CogiArt.Common) reads the question the docked bar got;
 * a stop command shows while the voice speaks. An owner message an external AI tool wrote carries a badge with the label and the last
 * four characters of the tool's key. An order opened from outside (a card, a link) is reported to the input bar (OrderFocusService),
 * and "new" makes the bar drop its order too.
 */
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { BackgroundRequestsService } from '../../application/shared/background-requests.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faPaperclip, faPlus, faStop } from '@fortawesome/free-solid-svg-icons';
import { TranslateModule } from '@ngx-translate/core';
import { KcBarRole, KcChatLineComponent } from '@cogiart/common/bar';
import { LanguageService } from '@cogiart/common/language';
import { SpeechOutputController } from '@cogiart/common/speech';
import { ShellFoldService } from '../../application/shell/shell-fold.service';
import { OrderFocusService } from '../../application/orders/order-focus.service';
import { ConversationChannelService } from '../../application/panel/conversation-channel.service';
import { OrderPostingService } from '../../application/orders/order-posting.service';
import { OrdersService } from '../../application/orders/orders.service';
import { WritingModelService } from '../../application/settings/writing-model.service';
import { apiErrorKey, isRoundConflict } from '../../application/shared/api-error.helper';
import { DockedBarService } from '../../application/bar/docked-bar.service';
import { ORDER_QUERY_PARAMETER } from '../../domain/constants/app-paths.constants';
import { OrderDetail } from '../../domain/models/orders/order-detail.interface';
import { OrderState } from '../../domain/models/orders/order-state.type';
import { WritingModel } from '../../domain/models/settings/writing-model.interface';
import { IconCommandDirective } from '../shared/icon-command/icon-command.directive';
import { KcPageTitleComponent } from '@cogiart/common/frame';
import { ShellSignalService } from '../../application/shell/shell-signal.service';
import { OrderPrivacyComponent } from '../shared/order-privacy/order-privacy.component';
import { LocalizedDateTimePipe } from '../shared/formats/localized-date-time.pipe';
import { ViaToolBadgeComponent } from '../shared/via-tool-badge/via-tool-badge.component';
import { DraftCardComponent } from '../workplace/draft-card/draft-card.component';
import { OwnerTextComponent } from '../shared/owner-text/owner-text.component';

const RELEASED: OrderState = 'Released';

@Component({
  selector: 'app-window',
  imports: [
    OwnerTextComponent,
    TranslateModule,
    KcPageTitleComponent,
    FaIconComponent,
    IconCommandDirective,
    OrderPrivacyComponent,
    DraftCardComponent,
    ViaToolBadgeComponent,
    KcChatLineComponent,
    LocalizedDateTimePipe,
  ],
  templateUrl: './window.component.html',
  styleUrl: './window.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(window:focus)': 'onWindowFocus()',
  },
})
export class WindowComponent implements OnInit {
  private readonly orders = inject(OrdersService);
  private readonly posting = inject(OrderPostingService);
  private readonly orderFocus = inject(OrderFocusService);
  private readonly conversation = inject(ConversationChannelService);
  private readonly writingModel = inject(WritingModelService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly background = inject(BackgroundRequestsService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fold = inject(ShellFoldService);

  readonly voice = inject(SpeechOutputController);

  readonly newIcon = faPlus;
  readonly attachIcon = faPaperclip;
  readonly stopIcon = faStop;
  readonly role = KcBarRole.WRITE;
  readonly language = inject(LanguageService).language;

  private readonly hosted = inject(ShellSignalService).inShellWindow();
  private readonly dockedBar = inject(DockedBarService);
  readonly settings = signal<WritingModel | null>(null);
  readonly orderId = signal<string | null>(null);
  readonly order = signal<OrderDetail | null>(null);
  readonly errorKey = signal<string | null>(null);
  readonly truncatedNote = signal(false);
  readonly cardRevision = signal(0);
  readonly busy = this.dockedBar.busy.asReadonly();

  readonly messages = computed(() => this.order()?.messages ?? []);

  ngOnInit(): void {
    this.voice.refresh();
    this.fold.folded$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.voice.stop());
    this.writingModel.get().subscribe((model) => this.settings.set(model));
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((parameters) => {
      const id = parameters.get(ORDER_QUERY_PARAMETER);
      if (id === this.orderId()) return;
      this.open(id);
      if (id !== null) this.orderFocus.focus(id);
    });
    this.posting.touchedElsewhere.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((orderId) => {
      if (this.busy()) return;
      this.background.run(() => {
        if (orderId === this.orderId()) this.refresh();
        else this.show(orderId);
      });
    });
    this.followDockedBar();
    if (this.route.snapshot.queryParamMap.get(ORDER_QUERY_PARAMETER) === null) this.openLatest();
  }

  /** The bar in the dock of this document sends the texts; the channel does not tell its own document. */
  private followDockedBar(): void {
    const id = this.route.snapshot.queryParamMap.get(ORDER_QUERY_PARAMETER);
    if (id !== null && this.dockedBar.takeCut(id)) this.truncatedNote.set(true);
    this.dockedBar.accepted.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((turn) => {
      this.truncatedNote.set(this.dockedBar.takeCut(turn.orderId));
      this.errorKey.set(null);
      this.show(turn.orderId);
      this.refresh();
    });
    this.dockedBar.refused.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((error) => {
      if (isRoundConflict(error)) this.refresh();
    });
  }

  startNew(): void {
    this.errorKey.set(null);
    this.truncatedNote.set(false);
    this.show(null);
    this.orderFocus.showHere(null);
    this.conversation.startNew();
    this.dockedBar.requestFocus();
  }

  refresh(): void {
    const id = this.orderId();
    if (id === null) return;
    this.cardRevision.update((value) => value + 1);
    this.load(id);
  }

  private openLatest(): void {
    this.orders.list().subscribe({
      next: (list) => {
        const latest = list.find((order) => order.state !== RELEASED);
        if (latest && this.orderId() === null && !this.busy()) this.show(latest.id);
      },
      error: (error: unknown) => this.errorKey.set(apiErrorKey(error)),
    });
  }

  private show(orderId: string | null): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { [ORDER_QUERY_PARAMETER]: orderId },
      replaceUrl: true,
    });
    if (orderId !== this.orderId()) this.open(orderId);
  }

  private open(orderId: string | null): void {
    this.orderId.set(orderId);
    this.order.set(null);
    if (!this.hosted && orderId !== null) this.orderFocus.showHere(orderId);
    if (orderId !== null) this.load(orderId);
  }

  private load(orderId: string): void {
    this.orders.get(orderId).subscribe({
      next: (order) => {
        if (this.orderId() === order.id) this.order.set(order);
      },
      error: (error: unknown) => this.errorKey.set(apiErrorKey(error)),
    });
  }

  onWindowFocus(): void {
    this.background.run(() => this.voice.refresh());
  }
}
