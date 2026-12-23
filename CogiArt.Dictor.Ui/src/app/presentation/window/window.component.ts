// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The answer window /w (about 420 px wide, outside the navigation chrome): the conversation of the current order (the owner's
 * messages and Dictor's questions), its draft card, the progress while Dictor works (up to 120 s with a model) and the shared
 * order input. A new text starts an order; while an order is open, the text answers Dictor's question or asks for a revision. A
 * line names where the text and the text of attachments go (the model of the task "writing" of the LLM area, or nowhere without
 * one; "on your PC" only for a loopback address of a provider that calls its stored address). Files attached to an owner message are named under it (marked when their text
 * was cut at Dictor's limit); files can be attached with the paperclip or dropped onto the input. Revising a verbatim
 * order puts the current body into the input, because its next text replaces the body completely. An order created or continued in
 * another window of the same origin (the input bar /bar) is picked up through the channel 'dictor'. The current order lives in the
 * query parameter "order"; opened without one, the window shows the newest order that is not released yet (the latest draft or
 * question), or the greeting when there is none. Dictor's voice (CogiArt.Common) reads only Dictor's new question aloud, and only
 * when the owner sent the text here and spoken replies are on (prepare in the send handler, then the question as one answer); a draft,
 * a refusal, the history and orders sent from the bar are never read. A stop command shows while the voice speaks; a new recording
 * stops it too. When the latest draft holds values typed in for placeholders, the server asks for consent before a revision of a model
 * order: the window asks once that the values go to the model and sends the same text again with the consent. An owner message an external AI tool wrote carries a badge with the label and the last four characters of the
 * tool's key. In a shell window the input bar is the only input: the window shows no field of its own, and the draft card takes
 * a revision itself. An order opened from outside (a card, a link) is reported to the input bar (OrderFocusService), and "new"
 * makes the bar drop its order too.
 */
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, OnInit, signal, viewChild } from '@angular/core';
import { BackgroundRequestsService } from '../../application/shared/background-requests.service';
import { kcReportUnsavedInput } from '@cogiart/common/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faPaperclip, faPlus, faStop } from '@fortawesome/free-solid-svg-icons';
import { TranslateModule } from '@ngx-translate/core';
import { SpeechOutputController } from '@cogiart/common/speech';
import { finalize, interval, Observable, Subscription } from 'rxjs';
import { ShellFoldService } from '../../application/shell/shell-fold.service';
import { OrderChangesService } from '../../application/orders/order-changes.service';
import { OrderFocusService } from '../../application/orders/order-focus.service';
import { ConversationChannelService } from '../../application/panel/conversation-channel.service';
import { OrderPostingService } from '../../application/orders/order-posting.service';
import { OrdersService } from '../../application/orders/orders.service';
import { WritingModelService } from '../../application/settings/writing-model.service';
import { apiErrorKey, isRoundConflict, needsInsertedValuesConsent, refusedFileName } from '../../application/shared/api-error.helper';
import { ORDER_QUERY_PARAMETER } from '../../domain/constants/app-paths.constants';
import { DocumentTemplate } from '../../domain/models/orders/document-template.interface';
import { OrderDetail } from '../../domain/models/orders/order-detail.interface';
import { OrderInput } from '../../domain/models/orders/order-input.interface';
import { OrderState } from '../../domain/models/orders/order-state.type';
import { OrderTurn } from '../../domain/models/orders/order-turn.interface';
import { WritingModel } from '../../domain/models/settings/writing-model.interface';
import { IconCommandDirective } from '../shared/icon-command/icon-command.directive';
import { InsertedValuesConfirmComponent } from '../shared/inserted-values-confirm/inserted-values-confirm.component';
import { KcPageTitleComponent } from '@cogiart/common/frame';
import { ShellSignalService } from '../../application/shell/shell-signal.service';
import { OrderInputComponent } from '../shared/order-input/order-input.component';
import { OrderPrivacyComponent } from '../shared/order-privacy/order-privacy.component';
import { ViaToolBadgeComponent } from '../shared/via-tool-badge/via-tool-badge.component';
import { DraftCardComponent } from '../workplace/draft-card/draft-card.component';

const SECOND_MS = 1000;
const RELEASED: OrderState = 'Released';

@Component({
  selector: 'app-window',
  imports: [
    TranslateModule,
    KcPageTitleComponent,
    FaIconComponent,
    IconCommandDirective,
    OrderInputComponent,
    OrderPrivacyComponent,
    DraftCardComponent,
    ViaToolBadgeComponent,
    InsertedValuesConfirmComponent,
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
  private readonly changes = inject(OrderChangesService);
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

  readonly hosted = inject(ShellSignalService).inShellWindow();
  readonly templates = signal<DocumentTemplate[]>([]);
  readonly settings = signal<WritingModel | null>(null);
  readonly orderId = signal<string | null>(null);
  readonly order = signal<OrderDetail | null>(null);
  readonly text = signal('');
  readonly files = signal<readonly File[]>([]);
  readonly busy = signal(false);
  readonly elapsed = signal(0);
  readonly errorKey = signal<string | null>(null);
  readonly errorName = signal<string | null>(null);
  readonly truncatedNote = signal(false);
  readonly cardRevision = signal(0);
  readonly awaitingConsent = signal<OrderInput | null>(null);

  readonly modelConfigured = computed(() => this.settings()?.configured ?? false);
  readonly revising = computed(() => {
    const order = this.order();
    return order !== null && order.state !== RELEASED;
  });
  readonly revisingVerbatim = computed(() => this.revising() && (this.order()?.verbatim ?? false));
  readonly messages = computed(() => this.order()?.messages ?? []);

  private readonly input = viewChild(OrderInputComponent);
  private timer: Subscription | null = null;

  constructor() {
    kcReportUnsavedInput({ input: () => this.text().trim() !== '' || this.files().length > 0 });
    this.destroyRef.onDestroy(() => this.timer?.unsubscribe());
  }

  ngOnInit(): void {
    this.voice.refresh();
    this.fold.folded$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.voice.stop());
    this.orders.templates().subscribe({
      next: (templates) => this.templates.set(templates),
      error: (error: unknown) => this.errorKey.set(apiErrorKey(error)),
    });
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
    if (this.route.snapshot.queryParamMap.get(ORDER_QUERY_PARAMETER) === null) this.openLatest();
  }

  submit(order: OrderInput, confirmInsertedValues = false): void {
    if (this.busy()) return;
    this.awaitingConsent.set(null);
    const current = this.order();
    const turn: Observable<OrderTurn> =
      current !== null && this.revising()
        ? this.posting.revise(current.id, order.text, order.files, confirmInsertedValues)
        : this.posting.post(order);
    this.voice.prepare();
    this.start();
    turn.pipe(finalize(() => this.stop())).subscribe({
      next: (result) => {
        this.speakQuestion(result.question);
        this.text.set('');
        this.files.set([]);
        this.truncatedNote.set(result.attachments.some((attachment) => attachment.truncated));
        this.show(result.orderId);
        this.refresh();
        this.changes.notify();
      },
      error: (error: unknown) => {
        this.voice.answer({ kind: 'cancel' });
        if (needsInsertedValuesConsent(error)) {
          this.awaitingConsent.set(order);
          return;
        }
        this.errorKey.set(apiErrorKey(error));
        this.errorName.set(refusedFileName(error));
        if (isRoundConflict(error) && current !== null) this.refresh();
      },
    });
  }

  confirmInsertedValues(): void {
    const order = this.awaitingConsent();
    this.awaitingConsent.set(null);
    if (order !== null && this.revising()) this.submit(order, true);
  }

  cancelInsertedValues(): void {
    this.awaitingConsent.set(null);
  }

  startNew(): void {
    this.awaitingConsent.set(null);
    this.errorKey.set(null);
    this.errorName.set(null);
    this.truncatedNote.set(false);
    this.show(null);
    this.conversation.startNew();
    this.input()?.focus();
  }

  reviseDraft(body: string): void {
    if (this.revisingVerbatim() && this.text().trim() === '') this.text.set(body);
    this.input()?.focus();
  }

  refresh(): void {
    const id = this.orderId();
    if (id === null) return;
    this.cardRevision.update((value) => value + 1);
    this.load(id);
  }

  private speakQuestion(question: string | null): void {
    if (question === null || question.trim() === '') {
      this.voice.answer({ kind: 'cancel' });
      return;
    }
    this.voice.answer({ kind: 'begin' });
    this.voice.answer({ kind: 'text', text: question });
    this.voice.answer({ kind: 'end' });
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
    this.awaitingConsent.set(null);
    this.orderId.set(orderId);
    this.order.set(null);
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

  private start(): void {
    this.busy.set(true);
    this.errorKey.set(null);
    this.errorName.set(null);
    this.truncatedNote.set(false);
    this.elapsed.set(0);
    this.timer = interval(SECOND_MS).subscribe((seconds) => this.elapsed.set(seconds + 1));
  }

  private stop(): void {
    this.busy.set(false);
    this.timer?.unsubscribe();
    this.timer = null;
  }

  onWindowFocus(): void {
    this.background.run(() => this.voice.refresh());
  }
}
