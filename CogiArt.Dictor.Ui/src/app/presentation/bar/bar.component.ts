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
 * (ShellFoldService): a recording ends and nothing is cleared; so the writing model is asked for again whenever the bar gets the focus. Without a session the bar shows a short sign-in hint; inside a client that
 * passes the sign-in on the bar, which has a session of its own there, asks silently (kcBarSignIn) and its command signs in
 * visibly, else the command opens the text window on the sign-in page. The session is checked again when the bar gets the focus
 * or becomes visible.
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
 *
 * With docked (the bar dock of a plain browser, the one input of the page) the same bar takes everything the input of a page offered
 * before: a field of several lines that grows (Enter sends, Shift+Enter breaks the line, Ctrl+Enter sends too), the switch "take the
 * text exactly as written" with the choice of the format, the attached files as a list with their sizes, the reason of an uncorrected
 * dictation and, away from the drafts and the answer window, the privacy lines while there is something to send. After an accepted
 * order it reads Dictor's question aloud and opens the conversation /w. It talks to the page of its own document directly
 * (OrderFocusService.shownHere, DockedBarService) instead of the channel 'dictor': the order the page shows is the one the next text
 * belongs to, and arriving at the drafts or asking for a new order lets every held order go. There it keeps no window signals, takes
 * no hand-over, never takes the focus by itself and counts its text as unsaved only for leaving or reloading, not for a navigation.
 * @param docked - The bar is the content of the bar dock of the browser (default false: the window of the client)
 * @param locked - The dock is folded: the space bar and the microphone talk nothing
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
  input,
  OnInit,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { kcBarSignIn, KcLinkedSignInService, KcShellSignOutService, KcSignInPhase } from '@cogiart/common/auth';
import { kcReportUnsavedInput, KcRefuseHeldKeyDirective } from '@cogiart/common/core';
import { SessionState } from '../../domain/models/session/session-state.type';
import { SignInRow } from './sign-in-row.interface';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  KcBarComponent,
  KcBarDictation,
  KcBarFieldActionsDirective,
  KcBarFieldDirective,
  KcBarRoleName,
  KcBarBelowDirective,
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
  KcBarButton,
  KcBarCommand,
  KcBarContent,
  KcBarReplacement,
  KcBarStatus,
  kcBarTexts,
} from '@cogiart/common/bar';
import { KC_SPEECH_SETTINGS_OPENER, KcShellHandOverModeName } from '@cogiart/common/core';
import { SpeechInputController, SpeechOutputController, SpeechSettingsRevisionService } from '@cogiart/common/speech';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faRightToBracket, faXmark } from '@fortawesome/free-solid-svg-icons';
import { TranslateModule } from '@ngx-translate/core';
import { filter, finalize, interval, map, Observable, Subscription } from 'rxjs';
import { DockedBarService } from '../../application/bar/docked-bar.service';
import { OrderChangesService } from '../../application/orders/order-changes.service';
import { DRAFTS_URL, ORDER_QUERY_PARAMETER, WINDOW_URL, SETTINGS_URL } from '../../domain/constants/app-paths.constants';
import { DOCKED_FIELD_MAX_ROWS, TALK_PLACEHOLDER_KEY } from '../../domain/constants/talk-placeholder.constants';
import { fileSizeLabel } from '../../domain/helpers/file-size.helper';
import { WritingModel } from '../../domain/models/settings/writing-model.interface';
import { OrderPrivacyComponent } from '../shared/order-privacy/order-privacy.component';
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
import { SETTINGS_APP_LINK_SECTION } from '../../domain/constants/settings-sections.constants';
import { BarRoleController } from './bar-role.controller';
import { OrderSubjectPipe } from '../shared/formats/order-subject.pipe';

const SECOND_MS = 1000;
const RELEASED: OrderState = 'Released';
const AWAITING_ANSWER: OrderState = 'AwaitingAnswer';
const SIGNED_OUT: SessionState = 'SignedOut';
const PAGE_VISIBLE: DocumentVisibilityState = 'visible';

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
    KcBarFieldActionsDirective,
    BarAttachmentsComponent,
    InsertedValuesConfirmComponent,
    KcBarBelowDirective,
    OrderPrivacyComponent,
    KcRefuseHeldKeyDirective,
  ],
  providers: [BarRoleController, SpeechInputController, { provide: KC_SPEECH_SETTINGS_OPENER, useFactory: barSpeechSettingsOpener }],
  templateUrl: './bar.component.html',
  styleUrl: './bar.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(window:focus)': 'onFocus()',
    '(document:visibilitychange)': 'onVisibilityChange()',
    '(dragover)': 'onDragOver($event)',
    '(drop)': 'onDrop($event)',
    '(keydown.alt.n)': 'onNewLetterKey($event)',
    '(dragleave)': 'dragging.set(false)',
    '[class.bar-docked]': 'docked()',
    '[class.bar-dragging]': 'dragging()',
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

  private readonly router = inject(Router);
  private readonly changes = inject(OrderChangesService);
  private readonly dockedBar = inject(DockedBarService);

  readonly docked = input(false);
  readonly locked = input(false);
  readonly voice = inject(SpeechOutputController);
  readonly speech = inject(SpeechInputController);
  readonly roles = inject(BarRoleController);
  readonly escapeScope = KcBarEscapeScope.DOCUMENT;
  readonly barScope = KcBarEscapeScope.BAR;
  readonly textMaxLength = OWNER_TEXT_MAX_LENGTH;
  readonly signInIcon = faRightToBracket;
  readonly unbindIcon = faXmark;
  readonly fieldMaxRows = DOCKED_FIELD_MAX_ROWS;
  private readonly texts = kcBarTexts();
  private readonly fileKeys = new WeakMap<File, string>();
  private fileCount = 0;
  readonly settings = signal<WritingModel | null>(null);
  readonly verbatimChosen = signal(false);
  readonly templateKey = signal('');
  readonly dragging = signal(false);
  private readonly url = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map(() => this.router.url),
    ),
    { initialValue: this.router.url },
  );
  readonly verbatimTemplates = computed(() => this.templates().filter((template) => template.verbatimAllowed));
  readonly verbatim = computed(() => this.verbatimChosen() || !this.modelConfigured());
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
    verbatimChosen: this.docked() && this.verbatimChosen(),
    templateKey: this.templateKey(),
  }));
  readonly orderOptionsShown = computed(() => this.docked() && this.signedIn() && !this.holding() && !this.revising());
  readonly privacyShown = computed(() => {
    if (!this.docked() || !this.signedIn() || (this.text().trim() === '' && this.files().length === 0)) return false;
    const path = this.url().split(/[?#]/)[0];
    return path !== WINDOW_URL && path !== DRAFTS_URL;
  });
  private readonly shownSubject = computed(() => {
    const subject = this.orderSubject();
    return subject === null ? null : new OrderSubjectPipe().transform(subject, this.texts()('owner-text.pasted-label'));
  });
  readonly canFold = computed(() => !this.busy() && this.speech.phase() === 'idle' && !this.voice.speaking() && this.awaitingConsent() === null);
  readonly target = computed(() => {
    if (this.canStartNewLetter()) {
      const subject = this.shownSubject();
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
        if (!asksSource || name === null || !linked) return { key: 'bar.sign-in-needed', name, offered: true };
        return { key: atHouse ? 'bar.source-not-usable-house' : 'bar.source-not-usable', name, offered: true };
      case KcSignInPhase.OWN_CHOSEN:
        return { key: 'bar.sign-in-needed', name, offered: true };
      case KcSignInPhase.SOURCE_UNREACHABLE:
        if (atHouse) return { key: name === null ? 'bar.source-unreachable-generic-house' : 'bar.source-unreachable-house', name, offered: true };
        return { key: name === null ? 'bar.source-unreachable-generic' : 'bar.source-unreachable', name, offered: true };
      case KcSignInPhase.NEEDS_PERSON:
        return { key: 'bar.sign-in-needed', name, offered: true };
      case KcSignInPhase.WAITING:
        return { key: 'auth.linked.waiting', name, offered: true };
      default:
        return { key: name === null ? 'auth.linked.opening-generic' : 'auth.linked.opening', name, offered: false };
    }
  });
  readonly showLoading = computed(() => !this.signedIn() && !this.unreachable() && !this.sessionKnown());
  readonly talkModeShown = computed(() => this.speech.available() && this.speech.talkMode());
  readonly placeholder = computed(() => {
    if (this.revising()) {
      const subject = this.shownSubject();
      if (subject !== null) return { key: this.subjectKey(), subject };
      return { key: this.revisingVerbatim() ? 'window.placeholder-revise-verbatim' : 'window.placeholder-revise', subject };
    }
    return { key: this.talkModeShown() ? TALK_PLACEHOLDER_KEY : 'window.placeholder', subject: null };
  });
  readonly uncorrected = computed(() => this.speech.uncorrected() && this.text().trim() !== '');

  private readonly field = viewChild(KcBarFieldDirective);
  private readonly frame = viewChild.required<KcBarComponent>('frame');
  private readonly attachments = viewChild(BarAttachmentsComponent);
  private readonly privacyLines = viewChild(OrderPrivacyComponent);
  private readonly barRef = viewChild<KcBarComponent>('frame');
  /** A frame draws this bar: nothing of it is seen, so everything it offers goes into its content. */
  private readonly remote = computed(() => this.barRef()?.remoteActive() === true);
  private talkModeSeen = false;
  private loaded = false;
  private followRun = 0;
  private boundByFocus = false;
  private readonly barSignIn = kcBarSignIn({
    signedOut: () => !this.docked() && this.session.state() === SIGNED_OUT,
    ownSignIn: () => this.shell.login(),
  });
  private waitingBinding: { readonly orderId: string | null } | null = null;
  private waitingShown: { readonly orderId: string | null } | null = null;
  private timer: Subscription | null = null;

  constructor() {
    kcReportUnsavedInput({
      input: () => (!this.docked() || this.router.currentNavigation() === null) && (this.text().trim() !== '' || this.files().length > 0),
    });
    effect(() => {
      if (!this.docked() && this.session.state() === SIGNED_OUT && this.linked.takesPart()) {
        untracked(() => {
          this.linked.loadSource();
        });
      }
    });
    effect(() => {
      if (this.linked.phase() === KcSignInPhase.SIGNED_IN) untracked(() => {
        if (!this.signedIn()) this.checkSession();
      });
    });
    this.destroyRef.onDestroy(() => this.timer?.unsubscribe());
    effect(() => {
      this.settingsRevision();
      if (this.signedIn()) untracked(() => this.speech.refresh());
    });
    effect(() => {
      this.speech.talkMode();
      untracked(() => {
        if (this.talkModeSeen && !this.docked()) this.focus();
        this.talkModeSeen = true;
      });
    });
    effect(() => {
      if (this.text().trim() === '') untracked(() => this.speech.resetCorrection());
    });
    effect(() => {
      const field = this.field();
      if (field !== undefined && !untracked(this.docked)) afterNextRender(() => field.focus(), { injector: this.injector });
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
    effect(() => {
      const first = this.verbatimTemplates()[0];
      if (first && !this.verbatimTemplates().some((template) => template.key === this.templateKey())) this.templateKey.set(first.key);
    });
    effect(() => {
      const shown = this.orderFocus.shownHere();
      if (shown !== null && this.docked()) untracked(() => this.showHere(shown));
    });
    effect(() => {
      if (this.docked()) this.dockedBar.busy.set(this.busy());
    });
  }

  ngOnInit(): void {
    if (this.docked()) {
      this.connectPage();
      return;
    }
    const root = this.document.documentElement;
    root.classList.add(BAR_PAGE_CLASS);
    this.destroyRef.onDestroy(() => root.classList.remove(BAR_PAGE_CLASS));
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

  /**
   * The bar dock: no window signals, no hand-over and no channel; the page of the same document tells what it shows and changes.
   * The guard of the page has checked the session already, so the bar asks only for its choices.
   */
  private connectPage(): void {
    if (this.signedIn()) this.background.run(() => this.loadChoices());
    this.changes.changed.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.refreshOrder());
    this.dockedBar.focusRequested.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.focus());
  }

  private showHere(shown: { readonly orderId: string | null }): void {
    if (this.busy()) {
      this.waitingShown = shown;
      return;
    }
    if (shown.orderId === null) {
      if (this.orderId() !== null || this.binding()) this.forgetOrder();
    } else if (shown.orderId !== this.orderId()) {
      this.rebind(shown.orderId);
    }
  }

  /** The held order was released, discarded or revised on the page: a gone one is let go. */
  private refreshOrder(): void {
    const id = this.orderId();
    if (id === null || this.busy() || this.binding()) return;
    this.binding.set(true);
    this.follow(id);
  }

  submit(order: OrderInput, confirmInsertedValues = false): void {
    if (this.busy() || this.binding() || this.holding()) return;
    this.awaitingConsent.set(null);
    const current = this.orderId();
    const turn: Observable<OrderTurn> =
      current !== null && this.revising()
        ? this.posting.revise(current, order.text, order.files, confirmInsertedValues)
        : this.posting.post(order);
    if (this.docked()) this.voice.prepare();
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
        if (this.docked()) this.showAnswer(result);
        else {
          this.answerShown.set(true);
          this.shell.sent(result.orderId);
        }
      },
      error: (error: unknown) => {
        if (this.docked()) this.voice.answer({ kind: 'cancel' });
        if (needsInsertedValuesConsent(error)) {
          this.awaitingConsent.set(order);
          return;
        }
        this.errorKey.set(apiErrorKey(error));
        this.errorName.set(refusedFileName(error));
        if (this.docked()) this.dockedBar.reportRefused(error);
      },
    });
  }

  private showAnswer(result: OrderTurn): void {
    if (result.question === null || result.question.trim() === '') {
      this.voice.answer({ kind: 'cancel' });
    } else {
      this.voice.answer({ kind: 'begin' });
      this.voice.answer({ kind: 'text', text: result.question });
      this.voice.answer({ kind: 'end' });
    }
    this.changes.notify();
    this.dockedBar.reportAccepted(result);
    void this.router.navigate([WINDOW_URL], { queryParams: { [ORDER_QUERY_PARAMETER]: result.orderId } });
  }

  chooseVerbatim(chosen: boolean): void {
    this.verbatimChosen.set(chosen);
    if (chosen && this.files().length > 0) {
      this.files.set([]);
      this.attachments()?.refuse();
    }
  }

  /** What stands beside the field, as the bar takes it: plain data in the language of the page. */
  readonly content = computed<KcBarContent>(() => {
    const text = this.texts();
    const placeholder = this.placeholder();
    return {
      status: [...this.statusTexts(), ...(this.remote() ? this.remoteStatus() : [])],
      replace: this.replacement(),
      buttons: [
        ...(this.holding()
          ? [{ key: 'release', id: 'bar-signed-out-continue', icon: 'sign-in', label: text('auth.linked.kept-continue'), place: 'field', tone: 'attention' } as const]
          : []),
        ...(this.remote() ? this.remoteButtons() : []),
      ],
      ...this.attachedFiles(),
      field: {
        label: text('window.input-label'),
        placeholder: text(placeholder.key, { subject: placeholder.subject || text('drafts.no-subject') }),
        maxLength: this.textMaxLength,
        modifierSends: this.docked(),
        acceptsFiles: this.docked() && this.signedIn(),
      },
    };
  });

  private statusTexts(): KcBarStatus[] {
    const text = this.texts();
    const lines: KcBarStatus[] = [];
    if (this.signedIn() && this.busy()) {
      lines.push({ key: 'progress', id: 'bar-progress', kind: 'busy', place: 'row', text: text('bar.working', { seconds: this.elapsed() }) });
    }
    const handOverKey = this.handOverKey();
    if (handOverKey) {
      const detail = text(this.handOverDetailKey()!, this.handOverParams());
      lines.push({ key: 'handover', id: 'bar-handover', kind: 'error', place: 'row', text: text(handOverKey, this.handOverParams()), detail, title: detail });
    }
    const errorKey = this.errorKey();
    if (this.signedIn() && errorKey) {
      const name = this.errorName();
      const short = text(errorKey);
      const long = name ? `${short} – ${name}` : short;
      lines.push({ key: 'error', id: 'bar-error', kind: 'error', place: 'row', text: this.docked() ? long : short, title: long });
    }
    if (this.holding()) {
      lines.push({ key: 'signed-out', id: 'bar-signed-out', kind: 'error', place: 'row', text: text('bar.signed-out-copy'), title: text('auth.linked.kept-notice'), wraps: true });
    }
    return lines;
  }

  /** The controls the bar otherwise holds as elements of its own. */
  private remoteButtons(): KcBarButton[] {
    const text = this.texts();
    const buttons: KcBarButton[] = [];
    const button = (key: string, icon: string, label: string, extra: Partial<KcBarButton> = {}): void => {
      buttons.push({ key, icon, label, place: 'field', ...extra });
    };
    if (!this.signedIn()) return buttons;
    if (this.unbindShown()) {
      button('unbind', 'remove', text('bar.unbind', { subject: this.target()?.subject || text('drafts.no-subject') }), { shortcut: 'Alt+N' });
    }
    if (this.awaitingConsent() !== null) {
      button('confirm-inserted', 'confirm', text('draft.inserted-values-confirm'), { tone: 'attention', disabled: this.busy() });
      button('cancel-inserted', 'remove', text('common.cancel'), { disabled: this.busy() });
    }
    const attachments = this.attachments();
    if (attachments && (!this.holding() || this.files().length > 0)) {
      const count = this.files().length;
      const label = count > 0 ? `${text('window.attach-count', { count })}\n${attachments.fileNames()}` : text(attachments.attachLabelKey());
      button('attach', 'attach', label, { disabled: !attachments.canAttach(), tone: count > 0 ? 'active' : 'default' });
    }
    if (this.orderOptionsShown()) {
      const chosen = this.verbatim();
      button('verbatim', 'verbatim', text('window.verbatim'), { pressed: chosen, tone: chosen ? 'active' : 'default', disabled: this.busy() || !this.modelConfigured() });
      const format = this.verbatimTemplates().find((template) => template.key === this.templateKey());
      if (chosen && format && this.verbatimTemplates().length > 1) {
        button('format', 'format', `${text('window.format')}: ${text(format.nameKey)}`, { disabled: this.busy() });
      }
    }
    if (this.privacyShown() && this.settings()?.configured === false && !this.session.signInAtHouse()) {
      button('providers', 'settings', text('window.link-providers'));
    }
    return buttons;
  }

  private remoteStatus(): KcBarStatus[] {
    const text = this.texts();
    const lines: KcBarStatus[] = [];
    const line = (key: string, kind: KcBarStatus['kind'], shown: string, quiet = false): void => {
      lines.push({ key, kind, place: 'below', text: shown, quiet });
    };
    if (!this.signedIn()) return lines;
    const target = this.target();
    if (target) line('target', 'hint', text(target.fullKey, { subject: target.subject || text('drafts.no-subject') }));
    if (this.awaitingConsent() !== null) line('inserted-values', 'error', text('draft.inserted-values-question'));
    const attach = this.attachments()?.attachError();
    if (attach) line('attach-error', 'error', attach.name ? `${text(attach.key)} – ${attach.name}` : text(attach.key));
    if (this.uncorrected()) line('uncorrected', 'hint', `${text('window.mic-uncorrected')}: ${text(`speech.correction.${this.speech.lastCorrection()}`)}`);
    if (this.privacyShown()) {
      const privacy = this.privacyLines()?.privacy();
      if (privacy) line('privacy', 'hint', text(privacy.key, { model: privacy.model }), true);
      line('privacy-speech', 'hint', text('window.privacy-speech'), true);
    }
    return lines;
  }

  onRemoteFiles(files: readonly File[]): void {
    this.attachments()?.take(files);
  }

  /** The person typed in a field drawn elsewhere for this one. */
  onRemoteInput(): void {
    this.speech.clearMessage();
    this.clearHandOverMessage();
  }

  private replacement(): KcBarReplacement | null {
    const text = this.texts();
    const action = (key: string, id: string, label: string): KcBarButton => ({ key, id, icon: 'sign-in', label: text(label), place: 'field', tone: 'attention' });
    if (this.showUnreachable()) {
      return { id: 'bar-unreachable-row', textId: 'bar-unreachable', text: text('bar.unreachable'), actions: [action('retry', 'bar-retry', 'bar.retry')] };
    }
    if (this.showSignInHint()) {
      const row = this.signInRow();
      const hint = text(row.key, { name: row.name });
      return { id: 'bar-sign-in-row', textId: 'bar-sign-in-hint', text: hint, title: hint, actions: row.offered ? [action('sign-in', 'bar-sign-in', 'bar.sign-in')] : [] };
    }
    return this.showLoading() ? { text: text('common.loading') } : null;
  }

  private attachedFiles(): Pick<KcBarContent, 'items' | 'itemsId' | 'itemsLabel' | 'itemsLayout'> {
    const text = this.texts();
    if (!this.docked()) return {};
    return {
      itemsId: 'bar-chips',
      itemsLabel: text('window.attach-list'),
      itemsLayout: 'below',
      items: this.files().map((file) => ({
        key: this.fileKey(file),
        kind: 'file',
        text: file.name,
        note: fileSizeLabel(file.size),
        remove: { label: text('window.attach-remove', { name: file.name }), text: text('window.attach-remove', { name: file.name }), disabled: this.busy() },
      })),
    };
  }

  /** One key per file, so that removing one does not turn another's button into it. */
  private fileKey(file: File): string {
    let key = this.fileKeys.get(file);
    if (key === undefined) {
      key = String(++this.fileCount);
      this.fileKeys.set(file, key);
    }
    return key;
  }

  run(command: KcBarCommand): void {
    if (command.kind === 'remove') {
      const file = this.files().find((candidate) => this.fileKey(candidate) === command.key);
      if (file !== undefined) this.removeFile(file);
    } else if (command.key === 'release') this.release();
    else if (command.key === 'retry') this.retry();
    else if (command.key === 'sign-in') this.signIn();
    else if (command.key === 'attach') this.attachments()?.openPicker();
    else if (command.key === 'verbatim') this.chooseVerbatim(!this.verbatim());
    else if (command.key === 'format') this.chooseNextFormat();
    else if (command.key === 'unbind') this.startNewLetter();
    else if (command.key === 'confirm-inserted') this.confirmInsertedValues();
    else if (command.key === 'cancel-inserted') this.cancelInsertedValues();
    else if (command.key === 'providers') void this.router.navigate([SETTINGS_URL], { fragment: SETTINGS_APP_LINK_SECTION });
  }

  private chooseNextFormat(): void {
    const formats = this.verbatimTemplates();
    const next = formats[(formats.findIndex((template) => template.key === this.templateKey()) + 1) % formats.length];
    if (next) this.templateKey.set(next.key);
  }

  removeFile(file: File): void {
    this.files.update((files) => files.filter((current) => current !== file));
    this.attachments()?.clearError();
  }

  onSendKey(event: Event): void {
    event.preventDefault();
    const field = this.field();
    if (field === undefined || !this.canSend()) return;
    const runs = field.takeSubmission();
    this.onSubmitted({ runs, text: runs.map((run) => run.text).join('') });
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
    this.text.set((event.target as HTMLInputElement | HTMLTextAreaElement).value);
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
    // Before adopting: a field that gets the focus now forgets what was announced to it.
    this.focus();
    this.field()?.adopt(next, dictation.origin);
    this.text.set(next);
    afterNextRender(() => this.announcedRuns.update((count) => count + 1), { injector: this.injector });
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
    if (this.session.state() === SIGNED_OUT && !this.docked()) this.barSignIn.signIn();
    else this.shell.login();
  }

  release(): void {
    this.shellSignOut.release();
  }

  retry(): void {
    this.checkSession();
  }

  onDragOver(event: DragEvent): void {
    if (event.defaultPrevented) return;
    this.attachments()?.onDragOver(event);
    this.dragging.set(this.docked() && event.defaultPrevented && this.takesAttachments() && !this.busy());
  }

  onDrop(event: DragEvent): void {
    this.dragging.set(false);
    if (!event.defaultPrevented) this.attachments()?.onDrop(event);
  }

  onFocus(): void {
    this.background.run(() => this.refreshOnFocus());
  }

  onVisibilityChange(): void {
    if (this.document.visibilityState === PAGE_VISIBLE && !this.signedIn()) this.background.run(() => this.checkSession(true));
  }

  private refreshOnFocus(): void {
    if (!this.signedIn()) {
      this.checkSession(true);
      return;
    }
    this.speech.refresh();
    if (this.docked()) this.voice.refresh();
    this.refreshWritingModel();
    const id = this.orderId();
    if (id !== null && !this.busy() && !this.binding()) this.follow(id);
    if (!this.docked()) this.focus();
  }

  private checkSession(askClient = false): void {
    this.session.refresh().subscribe((state) => {
      if (askClient) this.barSignIn.retry();
      if (state === 'SignedIn') this.background.run(() => this.loadChoices());
      if (!this.docked()) this.focus();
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
    if (this.docked()) this.voice.refresh();
    this.refreshWritingModel();
  }

  private refreshWritingModel(): void {
    this.writingModel.get().subscribe((model) => {
      this.settings.set(model);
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
    const shown = this.waitingShown;
    this.waitingShown = null;
    if (shown !== null) this.showHere(shown);
    afterNextRender(() => this.focus(), { injector: this.injector });
  }
}
