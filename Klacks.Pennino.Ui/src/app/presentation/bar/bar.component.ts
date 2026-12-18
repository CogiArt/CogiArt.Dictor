// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The input bar /bar (about 640 x 72 px, its own frameless transparent shell window), laid out like Distill's assistant bar, left to
 * right: the grip (a press with the primary button asks the shell to move the bar window while the button is held; inert in a browser), the right-pointing chevron that folds the bar back into
 * the circle, the shared order input in its one-line layout (text, microphone for dictation into the field, paperclip with the number of attached
 * files, which can also be dropped anywhere onto the bar, send), the gear that opens
 * the settings in the text window above the bar, and the speech-bubbles command that shows or hides the chat panel /panel docked to the bar (the
 * conversation; the input stays here); a short status (Pennino works, or an error) sits in the row. The first text starts an order, every
 * further text answers Pennino's question or asks for a revision of the same order, until that order is released (checked again
 * whenever the bar gets the focus back). When the latest draft holds values typed in for placeholders, the server asks for consent before a
 * revision of a model order: the bar asks once in its row and sends the same text again with the consent. After each turn the bar tells the shell, which shows the chat panel.
 * The chevron folds bar, chat panel and text window back into the circle; Escape hides a visible chat panel, else folds like the chevron (the
 * shell decides); Escape during a recording only drops the recording. answerShown is what the bar last asked for or caused, and it turns off when the
 * panel reports that it was closed (its cross or Escape there). When the owner starts a new conversation in the panel (the bin), the bar forgets its
 * current order, so the next text starts a new order. Without a session the bar shows a short sign-in
 * hint whose command opens the text window on the sign-in page; the session is checked again when the bar gets the focus.
 * The bar talks to the shell only through ShellSignalService (no Tauri IPC). The page background is transparent so that only the
 * rounded bar shows. When the shell loaded the page it reports ready at once (the shell shows the bar only then). The hint of
 * Klacks.Common that the local speech service does not answer (KC_SPEECH_SETTINGS_OPENER, provided here) opens the settings like
 * the gear inside a shell window and the speech section of /settings in a plain browser.
 */
import { DOCUMENT } from '@angular/common';
import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  Injector,
  OnInit,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { KC_SPEECH_SETTINGS_OPENER } from '@klacks/common/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faAngleRight, faComments, faGear, faGripVertical, faRightToBracket } from '@fortawesome/free-solid-svg-icons';
import { TranslateModule } from '@ngx-translate/core';
import { finalize, interval, Observable, Subscription } from 'rxjs';
import { OrderPostingService } from '../../application/orders/order-posting.service';
import { OrdersService } from '../../application/orders/orders.service';
import { ConversationChannelService } from '../../application/panel/conversation-channel.service';
import { SessionService } from '../../application/session/session.service';
import { WritingModelService } from '../../application/settings/writing-model.service';
import { apiErrorKey, needsInsertedValuesConsent, refusedFileName } from '../../application/shared/api-error.helper';
import { ShellSignalService } from '../../application/shell/shell-signal.service';
import { SpeechSettingsOpenerService } from '../../application/speech/speech-settings-opener.service';
import { DocumentTemplate } from '../../domain/models/orders/document-template.interface';
import { OrderInput } from '../../domain/models/orders/order-input.interface';
import { OrderState } from '../../domain/models/orders/order-state.type';
import { OrderTurn } from '../../domain/models/orders/order-turn.interface';
import { IconCommandDirective } from '../shared/icon-command/icon-command.directive';
import { InsertedValuesConfirmComponent } from '../shared/inserted-values-confirm/inserted-values-confirm.component';
import { OrderInputComponent } from '../shared/order-input/order-input.component';

const SECOND_MS = 1000;
const RELEASED: OrderState = 'Released';
const BAR_PAGE_CLASS = 'pennino-bar-page';
const ESCAPE_KEY = 'Escape';
const PRIMARY_BUTTON = 0;

const barSpeechSettingsOpener = (): (() => void) => {
  const bar = inject(BarComponent);
  return () => bar.openSpeechSettings();
};

@Component({
  selector: 'app-bar',
  imports: [TranslateModule, FaIconComponent, IconCommandDirective, OrderInputComponent, InsertedValuesConfirmComponent],
  providers: [{ provide: KC_SPEECH_SETTINGS_OPENER, useFactory: barSpeechSettingsOpener }],
  templateUrl: './bar.component.html',
  styleUrl: './bar.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(document:keydown)': 'onKeydown($event)',
    '(window:focus)': 'onFocus()',
    '(dragover)': 'onDragOver($event)',
    '(drop)': 'onDrop($event)',
  },
})
export class BarComponent implements OnInit {
  private readonly session = inject(SessionService);
  private readonly orders = inject(OrdersService);
  private readonly posting = inject(OrderPostingService);
  private readonly conversation = inject(ConversationChannelService);
  private readonly writingModel = inject(WritingModelService);
  private readonly shell = inject(ShellSignalService);
  private readonly speechSettings = inject(SpeechSettingsOpenerService);
  private readonly document = inject(DOCUMENT);
  private readonly destroyRef = inject(DestroyRef);
  private readonly injector = inject(Injector);

  readonly gripIcon = faGripVertical;
  readonly foldIcon = faAngleRight;
  readonly answerIcon = faComments;
  readonly settingsIcon = faGear;
  readonly signInIcon = faRightToBracket;

  readonly templates = signal<DocumentTemplate[]>([]);
  readonly modelConfigured = signal(false);
  readonly orderId = signal<string | null>(null);
  readonly orderState = signal<OrderState | null>(null);
  readonly orderVerbatim = signal(false);
  readonly text = signal('');
  readonly files = signal<readonly File[]>([]);
  readonly busy = signal(false);
  readonly elapsed = signal(0);
  readonly errorKey = signal<string | null>(null);
  readonly errorName = signal<string | null>(null);
  readonly answerShown = signal(false);
  readonly awaitingConsent = signal<OrderInput | null>(null);

  readonly signedIn = computed(() => this.session.state() === 'SignedIn');
  readonly sessionKnown = computed(() => this.session.state() !== null);
  readonly unreachable = computed(() => this.session.state() === null && this.session.checkFailed());
  readonly revising = computed(() => this.orderId() !== null && this.orderState() !== RELEASED);
  readonly revisingVerbatim = computed(() => this.revising() && this.orderVerbatim());

  private readonly input = viewChild(OrderInputComponent);
  private loaded = false;
  private timer: Subscription | null = null;

  constructor() {
    const root = this.document.documentElement;
    root.classList.add(BAR_PAGE_CLASS);
    this.destroyRef.onDestroy(() => {
      root.classList.remove(BAR_PAGE_CLASS);
      this.timer?.unsubscribe();
    });
  }

  ngOnInit(): void {
    this.shell.readyIfInShell();
    this.checkSession();
    this.posting.touchedElsewhere.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((orderId) => {
      if (!this.busy()) this.follow(orderId);
    });
    this.conversation.clearedElsewhere.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.forgetOrder());
    this.conversation.closedElsewhere.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.answerShown.set(false));
  }

  submit(order: OrderInput, confirmInsertedValues = false): void {
    if (this.busy()) return;
    this.awaitingConsent.set(null);
    const current = this.orderId();
    const turn: Observable<OrderTurn> =
      current !== null && this.revising()
        ? this.posting.revise(current, order.text, order.files, confirmInsertedValues)
        : this.posting.post(order);
    this.start();
    turn.pipe(finalize(() => this.stop())).subscribe({
      next: (result) => {
        this.text.set('');
        this.files.set([]);
        this.orderId.set(result.orderId);
        this.orderState.set(result.state);
        if (current !== result.orderId) this.orderVerbatim.set(order.verbatim);
        this.answerShown.set(true);
        this.shell.sent(result.orderId);
      },
      error: (error: unknown) => {
        if (needsInsertedValuesConsent(error)) {
          this.awaitingConsent.set(order);
          return;
        }
        this.errorKey.set(apiErrorKey(error));
        this.errorName.set(refusedFileName(error));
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

  close(): void {
    this.shell.close();
  }

  onGripDown(event: MouseEvent): void {
    if (event.button !== PRIMARY_BUTTON) return;
    event.preventDefault();
    this.shell.dragIfInShell();
  }

  toggleAnswer(): void {
    this.answerShown.update((shown) => !shown);
    this.shell.toggleAnswer();
  }

  openSettings(): void {
    this.shell.openSettings();
  }

  openSpeechSettings(): void {
    if (this.shell.inShellWindow()) this.openSettings();
    else this.speechSettings.open();
  }

  signIn(): void {
    this.shell.login();
  }

  retry(): void {
    this.checkSession();
  }

  onDragOver(event: DragEvent): void {
    if (!event.defaultPrevented) this.input()?.onDragOver(event);
  }

  onDrop(event: DragEvent): void {
    if (!event.defaultPrevented) this.input()?.onDrop(event);
  }

  onKeydown(event: KeyboardEvent): void {
    if (event.key !== ESCAPE_KEY) return;
    event.preventDefault();
    if (this.input()?.cancelSpeech()) return;
    this.answerShown.set(false);
    this.shell.escape();
  }

  onFocus(): void {
    if (!this.signedIn()) {
      this.checkSession();
      return;
    }
    const id = this.orderId();
    if (id !== null && !this.busy()) this.follow(id);
    this.input()?.focus();
  }

  private checkSession(): void {
    this.session.refresh().subscribe((state) => {
      if (state === 'SignedIn') this.loadChoices();
      this.input()?.focus();
    });
  }

  private loadChoices(): void {
    if (this.loaded) return;
    this.loaded = true;
    this.orders.templates().subscribe({
      next: (templates) => this.templates.set(templates),
      error: (error: unknown) => {
        this.loaded = false;
        this.errorKey.set(apiErrorKey(error));
      },
    });
    this.writingModel.get().subscribe((model) => this.modelConfigured.set(model.configured));
  }

  private forgetOrder(): void {
    this.orderId.set(null);
    this.orderState.set(null);
    this.orderVerbatim.set(false);
    this.awaitingConsent.set(null);
    this.errorKey.set(null);
    this.errorName.set(null);
  }

  private follow(orderId: string): void {
    this.orders.get(orderId).subscribe({
      next: (order) => {
        if (order.id !== this.orderId()) this.awaitingConsent.set(null);
        this.orderId.set(order.id);
        this.orderState.set(order.state);
        this.orderVerbatim.set(order.verbatim);
      },
      error: () => undefined,
    });
  }

  private start(): void {
    this.busy.set(true);
    this.errorKey.set(null);
    this.errorName.set(null);
    this.elapsed.set(0);
    this.timer = interval(SECOND_MS).subscribe((seconds) => this.elapsed.set(seconds + 1));
  }

  private stop(): void {
    this.busy.set(false);
    this.timer?.unsubscribe();
    this.timer = null;
    afterNextRender(() => this.input()?.focus(), { injector: this.injector });
  }
}
