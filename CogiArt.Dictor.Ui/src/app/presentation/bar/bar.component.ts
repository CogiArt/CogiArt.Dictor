// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The input bar /bar (about 640 x 72 px, its own frameless transparent shell window) on the shared input bar of CogiArt.Common (kc-bar, role
 * write: role stripe and icon, grip, fold, field, microphone, send, conversation toggle). Dictor fills the slots: the status (working,
 * error, consent for inserted values), the field (the text of the order; the field directive tags every change with its origin and the bar
 * announces the dictated text it writes), the paperclip with the number of attached files (files can also be dropped anywhere onto the bar,
 * unless the drop carries text, which the field takes as foreign text), and the sign-in or unreachable rows. The grip (a press with the primary button asks the shell to move the bar window while the button is
 * held; inert in a browser) and the fold (folds bar, chat panel and text window back into the circle) are the frame's. The microphone is the
 * headless speech input of CogiArt.Common (SpeechInputController, provided here, so the bar and the answer window each have their own); the frame
 * draws icon, level, speech message, the hint that the local speech service does not answer (KC_SPEECH_SETTINGS_OPENER, provided here: it opens
 * the settings in the text window inside a shell window and the speech section of /settings in a plain browser) and the "uncorrected" mark. A click on
 * the microphone switches the talk mode of this device (the field gets the focus), while it is on, holding the space bar in the field talks; the
 * recognised text is appended to the field, editable, and never sent by itself; a text that arrives while an order is being sent is dropped. The field is one line, only Enter without modifiers sends. The first text starts
 * an order, every further text answers Dictor's question or asks for a revision of the same order, until that order is released (checked again
 * whenever the bar gets the focus back). When the latest draft holds values typed in for placeholders, the server asks for consent before a
 * revision of a model order: the bar asks once in its row and sends the same text again with the consent. After each turn the bar tells the shell,
 * which shows the chat panel. Escape during a recording only drops the recording; otherwise it hides a visible chat panel, else folds like the fold
 * command (the shell decides). answerShown is what the bar last asked for or caused, and it turns off when the panel reports that it was closed
 * (its cross or Escape there). When the owner starts a new conversation in the panel (the bin), the bar forgets its current order, so the next text
 * starts a new order. While an order is held, the empty field names it, a typed text has the short target above it, and a × in the
 * right end of the field (also Alt+N) lets the order go: the next text starts a new order, the old draft stays in the drafts and the unsent text stays in the
 * field. The settings have no command of their own here: they are in the navigation, the tray and the circle. The client shell of contract 2 only hides a folded bar
 * (ShellFoldService): a recording ends and nothing is cleared; so the writing model is asked for again whenever the bar gets the focus. Without a session the bar shows a short sign-in hint whose command opens the text window on the sign-in page; the session
 * is checked again when the bar gets the focus.
 * With a client shell of contract 2 the bar recognises which app the typed or dictated text is meant for (BarRoleController): only the role
 * icon and the colour follow while typing, Enter hands the text over to that app, a click on the icon moves it to the next one at once.
 * The text stays in the field until the other bar took it; attached files are never handed over. The bar also takes text from the other
 * apps (KcHandOverTargetService): a new letter, sent at once only when the source is proven to run on this computer, else only put into
 * the field. The bar talks to the shell only through ShellSignalService (no Tauri IPC). The page background is
 * transparent. When the shell loaded the page it reports ready at once (the shell shows the bar only then).
 *
 * When the owner opens an order in the main window (OrderFocusService), the next text belongs to that order and the bar names it
 * (to which subject, or which one it changes); typed text stays, and the line shows where it goes. Back on the drafts that binding is
 * dropped and the bar says that the typed text starts a new order; an order the bar took up itself stays. While a turn is running,
 * the change waits for it.
 */
import { DOCUMENT } from '@angular/common';
import {
  afterNextRender,
  afterRenderEffect,
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  Injector,
  OnInit,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { KcLinkedSignInService, KcShellSignOutService, KcSignInPhase } from '@cogiart/common/auth';
import { kcReportUnsavedInput } from '@cogiart/common/core';
import { SessionState } from '../../domain/models/session/session-state.type';
import { SignInRow } from './sign-in-row.interface';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  KcBarComponent,
  KcBarDictation,
  KcBarFieldActionsDirective,
  KcBarFieldDirective,
  KcBarReplaceDirective,
  KcBarRoleName,
  KcBarEscapeScope,
  KcBarStatusDirective,
  KcBarSubmission,
  KcBarTextChange,
  KcHandOver,
  KcHandOverRefusal,
  KcHandOverResults,
  KcHandOverService,
  kcCutText,
  KcHandOverTargetService,
} from '@cogiart/common/bar';
import { KC_SPEECH_SETTINGS_OPENER, KcShellHandOverModeName } from '@cogiart/common/core';
import { SpeechInputController, SpeechSettingsRevisionService } from '@cogiart/common/speech';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faRightToBracket, faXmark } from '@fortawesome/free-solid-svg-icons';
import { TranslateModule } from '@ngx-translate/core';
import { finalize, interval, Observable, Subscription } from 'rxjs';
import { OrderFocusService } from '../../application/orders/order-focus.service';
import { OrderPostingService } from '../../application/orders/order-posting.service';
import { OrdersService } from '../../application/orders/orders.service';
import { ConversationChannelService } from '../../application/panel/conversation-channel.service';
import { SessionService } from '../../application/session/session.service';
import { BackgroundRequestsService } from '../../application/shared/background-requests.service';
import { WritingModelService } from '../../application/settings/writing-model.service';
import { apiErrorKey, needsInsertedValuesConsent, refusedFileName } from '../../application/shared/api-error.helper';
import { ShellFoldService } from '../../application/shell/shell-fold.service';
import { ShellSignalService } from '../../application/shell/shell-signal.service';
import { SpeechSettingsOpenerService } from '../../application/speech/speech-settings-opener.service';
import { OWNER_TEXT_MAX_LENGTH } from '../../domain/constants/order-limits.constants';
import { foreignRuns, receiveRefusal, singleLineRuns } from '../../domain/helpers/bar-hand-over.helper';
import { barOrderInput, barTakesAttachments } from '../../domain/helpers/bar-order.helper';
import { DocumentTemplate } from '../../domain/models/orders/document-template.interface';
import { OrderInput } from '../../domain/models/orders/order-input.interface';
import { OrderState } from '../../domain/models/orders/order-state.type';
import { OrderTurn } from '../../domain/models/orders/order-turn.interface';
import { IconCommandDirective } from '../shared/icon-command/icon-command.directive';
import { InsertedValuesConfirmComponent } from '../shared/inserted-values-confirm/inserted-values-confirm.component';
import { BarAttachmentsComponent } from '../shared/bar-attachments/bar-attachments.component';
import { TALK_PLACEHOLDER_KEY } from '../shared/order-input/order-input-mic.constants';
import { BarRoleController } from './bar-role.controller';

const SECOND_MS = 1000;
const RELEASED: OrderState = 'Released';
const AWAITING_ANSWER: OrderState = 'AwaitingAnswer';
const SIGNED_OUT: SessionState = 'SignedOut';

const BAR_PAGE_CLASS = 'dictor-bar-page';
const WORD_SEPARATOR = ' ';
const MODE_SEND: KcShellHandOverModeName = 'send';
const FILES_STAY_KEY = 'bar.handover-files';
const CHECK_FIRST_KEY = 'bar.handover-check-first';

const barSpeechSettingsOpener = (): (() => void) => {
  const bar = inject(BarComponent);
  return () => bar.openSpeechSettings();
};

@Component({
  selector: 'app-bar',
  imports: [
    TranslateModule,
    FaIconComponent,
    IconCommandDirective,
    KcBarComponent,
    KcBarFieldDirective,
    KcBarStatusDirective,
    KcBarReplaceDirective,
    KcBarFieldActionsDirective,
    BarAttachmentsComponent,
    InsertedValuesConfirmComponent,
  ],
  providers: [BarRoleController, SpeechInputController, { provide: KC_SPEECH_SETTINGS_OPENER, useFactory: barSpeechSettingsOpener }],
  templateUrl: './bar.component.html',
  styleUrl: './bar.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(window:focus)': 'onFocus()',
    '(dragover)': 'onDragOver($event)',
    '(drop)': 'onDrop($event)',
    '(keydown.alt.n)': 'onNewLetterKey($event)',
  },
})
export class BarComponent implements OnInit {
  private readonly session = inject(SessionService);
  private readonly linked = inject(KcLinkedSignInService);
  private readonly shellSignOut = inject(KcShellSignOutService);
  private readonly background = inject(BackgroundRequestsService);
  private readonly orders = inject(OrdersService);
  private readonly posting = inject(OrderPostingService);
  private readonly orderFocus = inject(OrderFocusService);
  private readonly conversation = inject(ConversationChannelService);
  private readonly writingModel = inject(WritingModelService);
  private readonly shell = inject(ShellSignalService);
  private readonly fold = inject(ShellFoldService);
  private readonly speechSettings = inject(SpeechSettingsOpenerService);
  private readonly document = inject(DOCUMENT);
  private readonly destroyRef = inject(DestroyRef);
  private readonly injector = inject(Injector);
  private readonly settingsRevision = inject(SpeechSettingsRevisionService).revision;
  private readonly handOver = inject(KcHandOverService);
  private readonly handOverTarget = inject(KcHandOverTargetService);

  readonly speech = inject(SpeechInputController);
  readonly roles = inject(BarRoleController);
  readonly escapeScope = KcBarEscapeScope.DOCUMENT;
  readonly textMaxLength = OWNER_TEXT_MAX_LENGTH;
  readonly signInIcon = faRightToBracket;
  readonly unbindIcon = faXmark;

  readonly templates = signal<DocumentTemplate[]>([]);
  readonly modelConfigured = signal(false);
  readonly orderId = signal<string | null>(null);
  readonly orderState = signal<OrderState | null>(null);
  readonly orderVerbatim = signal(false);
  private readonly orderSubject = signal<string | null>(null);
  private readonly binding = signal(false);
  private readonly retargeted = signal(false);
  readonly text = signal('');
  readonly files = signal<readonly File[]>([]);
  readonly busy = signal(false);
  readonly elapsed = signal(0);
  readonly errorKey = signal<string | null>(null);
  readonly errorName = signal<string | null>(null);
  readonly answerShown = signal(false);
  readonly awaitingConsent = signal<OrderInput | null>(null);
  private readonly handOverNotice = signal<string | null>(null);
  private readonly announcedRuns = signal(0);
  private readonly modelKnown = signal(false);
  private readonly templatesKnown = signal(false);

  readonly signedIn = computed(() => this.session.state() === 'SignedIn');
  readonly sessionKnown = computed(() => this.session.state() !== null);
  readonly unreachable = computed(() => this.session.state() === null && this.session.checkFailed());
  readonly revising = computed(() => this.orderId() !== null && this.orderState() !== RELEASED);
  readonly canStartNewLetter = computed(() => this.signedIn() && this.revising() && !this.busy());
  readonly revisingVerbatim = computed(() => this.revising() && this.orderVerbatim());
  readonly barState = computed(() => ({
    modelConfigured: this.modelConfigured(),
    revising: this.revising(),
    revisingVerbatim: this.revisingVerbatim(),
  }));
  readonly target = computed(() => {
    if (this.canStartNewLetter()) {
      const subject = this.orderSubject();
      if (subject === null) return { id: 'bar-revising', key: 'bar.revising', fullKey: 'bar.revising', subject };
      const key = this.orderState() === AWAITING_ANSWER ? 'bar.answering' : 'bar.changing';
      return { id: 'bar-revising', key, fullKey: this.subjectKey(), subject };
    }
    const newOrder = this.signedIn() && !this.busy() && !this.revising() && this.retargeted() && this.text().trim() !== '';
    return newOrder ? { id: 'bar-new-target', key: 'bar.new-target', fullKey: 'bar.new-target', subject: null } : null;
  });
  readonly empty = computed(() => this.text() === '');
  readonly unbindShown = computed(
    () => !this.holding() && this.canStartNewLetter() && this.awaitingConsent() === null && this.speech.phase() === 'idle',
  );
  readonly takesAttachments = computed(() => barTakesAttachments(this.barState()));
  readonly holding = this.shellSignOut.holding;
  readonly canSend = computed(() => !this.holding() && this.signedIn() && !this.busy() && !this.binding() && !this.handOver.pending() && this.text().trim() !== '');
  readonly roleLocked = computed(
    () => this.revising() || this.busy() || this.awaitingConsent() !== null || this.files().length > 0,
  );
  private readonly nothingToMove = computed(() => this.text().trim() === '' && this.speech.phase() === 'idle');
  private readonly heldHere = computed(() => this.busy() || this.awaitingConsent() !== null);
  readonly roleSwitchable = computed(() => {
    if (this.handOver.pending()) return false;
    if (this.heldHere() && this.speech.phase() !== 'idle') return false;
    if (this.nothingToMove() || this.heldHere()) return this.roles.switchable().length > 1;
    return this.signedIn() && this.roles.clickable().length > 1;
  });
  readonly handOverKey = computed(() => this.handOverNotice() ?? this.handOver.failureKey());
  readonly handOverDetailKey = computed(() => this.handOverNotice() ?? this.handOver.failureDetailKey());
  readonly handOverParams = this.handOver.failureParams;
  readonly showUnreachable = computed(() => !this.signedIn() && this.unreachable());
  readonly showSignInHint = computed(() => !this.signedIn() && !this.unreachable() && this.sessionKnown());
  readonly signInRow = computed((): SignInRow => {
    const name = this.linked.sourceName();
    const asksSource = this.linked.takesPart() && this.session.state() === SIGNED_OUT;
    const phase = asksSource ? this.linked.phase() : KcSignInPhase.OWN_SIGN_IN;
    const linked = typeof this.linked.connection() === 'string';
    const atHouse = this.session.signInAtHouse();
    switch (phase) {
      case KcSignInPhase.OWN_SIGN_IN:
        if (!asksSource || name === null || !linked) return { key: 'bar.sign-in-needed', name, command: 'window' };
        return { key: atHouse ? 'bar.source-not-usable-house' : 'bar.source-not-usable', name, command: 'window' };
      case KcSignInPhase.OWN_CHOSEN:
        return { key: 'bar.sign-in-needed', name, command: 'window' };
      case KcSignInPhase.SOURCE_UNREACHABLE:
        if (atHouse) return { key: name === null ? 'bar.source-unreachable-generic-house' : 'bar.source-unreachable-house', name, command: 'window' };
        return { key: name === null ? 'bar.source-unreachable-generic' : 'bar.source-unreachable', name, command: 'window' };
      case KcSignInPhase.NEEDS_PERSON:
        return { key: 'bar.sign-in-needed', name, command: 'source' };
      case KcSignInPhase.WAITING:
        return { key: 'auth.linked.waiting', name, command: 'source' };
      default:
        return { key: name === null ? 'auth.linked.opening-generic' : 'auth.linked.opening', name, command: null };
    }
  });
  readonly showLoading = computed(() => !this.signedIn() && !this.unreachable() && !this.sessionKnown());
  readonly talkModeShown = computed(() => this.speech.available() && this.speech.talkMode());
  readonly placeholder = computed(() => {
    if (this.revising()) {
      const subject = this.orderSubject();
      if (subject !== null) return { key: this.subjectKey(), subject };
      return { key: this.revisingVerbatim() ? 'window.placeholder-revise-verbatim' : 'window.placeholder-revise', subject };
    }
    return { key: this.talkModeShown() ? TALK_PLACEHOLDER_KEY : 'window.placeholder', subject: null };
  });
  readonly uncorrected = computed(() => this.speech.uncorrected() && this.text().trim() !== '');

  private readonly field = viewChild(KcBarFieldDirective);
  private readonly frame = viewChild.required<KcBarComponent>('frame');
  private readonly attachments = viewChild(BarAttachmentsComponent);
  private talkModeSeen = false;
  private loaded = false;
  private followRun = 0;
  private boundByFocus = false;
  private waitingBinding: { readonly orderId: string | null } | null = null;
  private timer: Subscription | null = null;

  constructor() {
    kcReportUnsavedInput({ input: () => this.text().trim() !== '' || this.files().length > 0 });
    effect(() => {
      if (this.session.state() === SIGNED_OUT && this.linked.takesPart()) {
        untracked(() => {
          this.linked.loadSource();
          void this.linked.open();
        });
      }
    });
    effect(() => {
      if (this.linked.phase() === KcSignInPhase.SIGNED_IN) untracked(() => {
        if (!this.signedIn()) this.checkSession();
      });
    });
    const root = this.document.documentElement;
    root.classList.add(BAR_PAGE_CLASS);
    this.destroyRef.onDestroy(() => {
      root.classList.remove(BAR_PAGE_CLASS);
      this.timer?.unsubscribe();
    });
    effect(() => {
      this.settingsRevision();
      if (this.signedIn()) untracked(() => this.speech.refresh());
    });
    effect(() => {
      this.speech.talkMode();
      untracked(() => {
        if (this.talkModeSeen) this.focus();
        this.talkModeSeen = true;
      });
    });
    effect(() => {
      if (this.text().trim() === '') untracked(() => this.speech.resetCorrection());
    });
    effect(() => {
      const field = this.field();
      if (field !== undefined) afterNextRender(() => field.focus(), { injector: this.injector });
    });
    effect(() => {
      if (this.text().trim() === '' && this.speech.phase() === 'idle' && !this.handOver.pending()) {
        untracked(() => this.roles.forgetChoice());
      }
    });
    afterRenderEffect(() => {
      this.text();
      this.announcedRuns();
      this.roles.observe(this.field()?.runs() ?? [], this.roleLocked());
    });
  }

  ngOnInit(): void {
    this.shell.readyIfInShell();
    this.destroyRef.onDestroy(
      this.handOverTarget.register({
        check: (handOver) => this.refusalOf(handOver),
        commit: (handOver) => this.receive(handOver),
      }),
    );
    this.background.run(() => this.checkSession());
    this.posting.touchedElsewhere.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((orderId) => {
      if (!this.busy() && !this.binding()) this.background.run(() => this.follow(orderId));
    });
    this.orderFocus.focusedElsewhere.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((orderId) => this.rebind(orderId));
    this.orderFocus.releasedElsewhere.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.rebind(null));
    this.conversation.clearedElsewhere.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.forgetOrder());
    this.conversation.closedElsewhere.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.answerShown.set(false));
    this.fold.folded$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.endRecording());
  }

  submit(order: OrderInput, confirmInsertedValues = false): void {
    if (this.busy() || this.binding() || this.holding()) return;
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
        if (current !== result.orderId) {
          this.orderVerbatim.set(order.verbatim);
          this.orderSubject.set(null);
          this.boundByFocus = false;
        }
        this.retargeted.set(false);
        this.loadSubject(result.orderId);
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

  startNewLetter(): void {
    this.forgetOrder();
    this.focus();
  }

  onNewLetterKey(event: Event): void {
    if (!this.canStartNewLetter()) return;
    event.preventDefault();
    this.startNewLetter();
  }

  close(): void {
    this.shell.close();
  }

  onGripDown(): void {
    this.shell.dragIfInShell();
  }

  onEscape(): void {
    this.answerShown.set(false);
    this.shell.escape();
  }

  onFieldInput(event: Event): void {
    this.text.set((event.target as HTMLInputElement).value);
    this.speech.clearMessage();
    this.clearHandOverMessage();
  }

  onTextChange(change: KcBarTextChange): void {
    this.text.set(change.text);
  }

  onSubmitted(submission: KcBarSubmission): void {
    this.clearHandOverMessage();
    const target = this.roles.targetAtSend(submission.runs, this.roleLocked());
    if (target !== null) {
      if (this.files().length > 0) this.handOverNotice.set(FILES_STAY_KEY);
      else void this.handOverTo(target);
      return;
    }
    this.speech.resetCorrection();
    this.attachments()?.clearError();
    this.submit(barOrderInput(submission.text, this.files(), this.templates(), this.barState()));
  }

  onDictated(dictation: KcBarDictation): void {
    if (this.busy()) return;
    const current = this.text().trimEnd();
    const joined = current === '' ? dictation.text : `${current}${WORD_SEPARATOR}${dictation.text}`;
    const next = kcCutText(joined, this.textMaxLength);
    this.field()?.adopt(next, dictation.origin);
    this.text.set(next);
    afterNextRender(() => this.announcedRuns.update((count) => count + 1), { injector: this.injector });
    this.focus();
  }

  onRoleIcon(): void {
    if (!this.roleSwitchable()) return;
    this.clearHandOverMessage();
    const target = this.roles.next();
    if (this.roles.isOwn(target)) {
      this.roles.choose(target);
    } else {
      const stays = this.heldHere() || (this.nothingToMove() && this.text() !== '');
      const moves = !stays && !this.nothingToMove() && this.roles.available().includes(target);
      if (moves && this.files().length > 0) {
        this.handOverNotice.set(FILES_STAY_KEY);
        return;
      }
      if (moves) this.roles.choose(target);
      if (stays) this.handOver.switchTo(target);
      else void this.pressRole(target);
    }
    this.focus();
  }

  focus(): void {
    this.field()?.focus();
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
    if (this.signInRow().command === 'source') void this.linked.signIn();
    else this.shell.login();
  }

  release(): void {
    this.shellSignOut.release();
  }

  retry(): void {
    this.checkSession();
  }

  onDragOver(event: DragEvent): void {
    if (!event.defaultPrevented) this.attachments()?.onDragOver(event);
  }

  onDrop(event: DragEvent): void {
    if (!event.defaultPrevented) this.attachments()?.onDrop(event);
  }

  onFocus(): void {
    this.background.run(() => this.refreshOnFocus());
  }

  private refreshOnFocus(): void {
    if (!this.signedIn()) {
      this.checkSession();
      if (this.linked.takesPart()) void this.linked.retryQuietly();
      return;
    }
    this.speech.refresh();
    this.refreshWritingModel();
    const id = this.orderId();
    if (id !== null && !this.busy() && !this.binding()) this.follow(id);
    this.focus();
  }

  private checkSession(): void {
    this.session.refresh().subscribe((state) => {
      if (state === 'SignedIn') this.background.run(() => this.loadChoices());
      this.focus();
    });
  }

  private loadChoices(): void {
    if (this.loaded) return;
    this.loaded = true;
    this.orders.templates().subscribe({
      next: (templates) => {
        this.templates.set(templates);
        this.templatesKnown.set(true);
      },
      error: (error: unknown) => {
        this.loaded = false;
        this.errorKey.set(apiErrorKey(error));
      },
    });
    this.refreshWritingModel();
  }

  private refreshWritingModel(): void {
    this.writingModel.get().subscribe((model) => {
      this.modelConfigured.set(model.configured);
      this.modelKnown.set(true);
    });
  }

  private async handOverTo(role: KcBarRoleName): Promise<void> {
    const outcome = await this.handOver.send(this.frame(), role, MODE_SEND);
    if (outcome === KcHandOverResults.TAKEN) this.speech.resetCorrection();
    else this.focus();
  }

  private async pressRole(role: KcBarRoleName): Promise<void> {
    const outcome = await this.handOver.pressRole(this.frame(), role);
    if (outcome === KcHandOverResults.SWITCHED) this.roles.showOwn();
    else if (outcome === KcHandOverResults.TAKEN) this.speech.resetCorrection();
    else this.focus();
  }

  private clearHandOverMessage(): void {
    this.handOverNotice.set(null);
    this.handOver.clearFailure();
  }

  private refusalOf(handOver: KcHandOver): KcHandOverRefusal | null {
    const sends = handOver.mode === MODE_SEND && handOver.provenOnThisPc;
    return receiveRefusal({
      signedIn: this.signedIn(),
      sessionKnown: this.sessionKnown(),
      ready: !sends || (this.modelKnown() && (this.modelConfigured() || this.templatesKnown())),
      occupied: this.occupied(),
      length: handOver.text.length,
      maxLength: this.textMaxLength,
    });
  }

  private occupied(): boolean {
    return (
      this.busy() ||
      this.speech.phase() !== 'idle' ||
      this.text().trim() !== '' ||
      this.files().length > 0 ||
      this.awaitingConsent() !== null
    );
  }

  private receive(handOver: KcHandOver): void {
    const send = handOver.mode === MODE_SEND;
    const trusted = handOver.provenOnThisPc;
    const free = !this.occupied();
    const lines = singleLineRuns(handOver.runs);
    const runs = trusted ? lines : foreignRuns(lines);
    this.clearHandOverMessage();
    if (!this.busy()) this.forgetOrder();
    if (this.field() === undefined) this.text.set(runs.map((run) => run.text).join(''));
    else this.frame().takeOver(runs);
    this.roles.keepOwn();
    if (send && !trusted) this.handOverNotice.set(CHECK_FIRST_KEY);
    else if (send && free && this.field() !== undefined) {
      this.submit(barOrderInput(this.text(), [], this.templates(), this.barState()));
    }
    this.focus();
  }

  private endRecording(): void {
    if (this.speech.phase() === 'recording') this.speech.toggle();
    else if (this.speech.phase() === 'starting') this.speech.cancel();
  }

  private forgetOrder(): void {
    this.followRun++;
    this.orderId.set(null);
    this.orderState.set(null);
    this.orderVerbatim.set(false);
    this.orderSubject.set(null);
    this.binding.set(false);
    this.retargeted.set(true);
    this.boundByFocus = false;
    this.awaitingConsent.set(null);
    this.errorKey.set(null);
    this.errorName.set(null);
  }

  private follow(orderId: string): void {
    const run = this.followRun;
    this.orders.get(orderId).subscribe({
      next: (order) => {
        if (run !== this.followRun) return;
        if (order.id !== this.orderId()) this.awaitingConsent.set(null);
        this.orderId.set(order.id);
        this.orderState.set(order.state);
        this.orderVerbatim.set(order.verbatim);
        this.orderSubject.set(order.subject);
        this.binding.set(false);
      },
      error: (error: unknown) => {
        if (run !== this.followRun || !this.binding()) return;
        this.forgetOrder();
        this.errorKey.set(apiErrorKey(error));
      },
    });
  }

  private subjectKey(): string {
    if (this.orderState() === AWAITING_ANSWER) return 'bar.placeholder-answer';
    return this.orderVerbatim() ? 'bar.placeholder-replace' : 'bar.placeholder-change';
  }

  private loadSubject(orderId: string): void {
    this.orders.get(orderId).subscribe({
      next: (order) => {
        if (order.id === this.orderId()) this.orderSubject.set(order.subject);
      },
      error: () => undefined,
    });
  }

  private rebind(orderId: string | null): void {
    if (this.busy()) {
      this.waitingBinding = { orderId };
      return;
    }
    if (orderId === null) {
      if (this.boundByFocus) this.forgetOrder();
      return;
    }
    this.followRun++;
    this.boundByFocus = true;
    this.binding.set(true);
    this.retargeted.set(true);
    this.errorKey.set(null);
    this.errorName.set(null);
    this.clearHandOverMessage();
    this.follow(orderId);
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
    const waiting = this.waitingBinding;
    this.waitingBinding = null;
    if (waiting !== null) this.rebind(waiting.orderId);
    afterNextRender(() => this.focus(), { injector: this.injector });
  }
}
