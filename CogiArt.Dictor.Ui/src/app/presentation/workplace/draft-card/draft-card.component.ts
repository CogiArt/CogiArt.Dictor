// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The draft card of an order (route /orders/:id, and embedded in the answer window /w): the current draft with its format chip
 * and file symbol ("Letter · Word", "Table · Excel", "Presentation · PowerPoint", "E-mail or text · Markdown"), the server total of an offer (as printed in the document; older
 * drafts format it here), a note when the recipient's language is not offered and the draft is English, the
 * number of sheets and rows of a table, the number of slides of a deck, its preview (pages of the PDF for Word, Excel and PowerPoint, a
 * safe formatted view for Markdown, or the banner "no preview"), the outline of a deck with its speaker notes, the start of its SHA-256 and the commands as icons: release (sends the shown SHA-256,
 * then downloads the filed file), revise and discard (after an in-page confirm). While the draft holds Auditus placeholders (NAME-0001 …)
 * the card warns, offers one input per placeholder (the server puts the values in and makes the files again, no model involved), and
 * the release and the download ask once in the page before they go on. When the draft holds values typed in for placeholders, a revision
 * of a model order asks once that they go to the model (also when the server asks for that consent). On the page, revise opens a text field (a new text
 * for a verbatim order, a change request for a model order); embedded, it asks the window to focus its own input. A released order
 * offers the download of its filing. A round conflict reloads the order. On its own page the card reports its order to the input bar and loads it again when another window sent a new turn for it (not over a revision being written). An order without a draft yet (Dictor asked a question)
 * shows no card. A question Dictor still waits on is shown on the order page at once. When the card is given another order (the address changes), nothing of the one before stays: not its text, not an open
 * revision or question, and no late answer about it; a command still running for it ends on its own and only a toast reports it. An
 * order that does not exist (unknown or deleted, e.g. from a jump of another app) is said with a way to the drafts.
 * In the chat panel the card is compact: format symbol, title, type and state, and the commands open (the full page in the normal window),
 * release and download, plus the placeholder inputs and the in-page questions before release and download; revise and discard stay on the
 * full page, a revision is typed into the bar.
 * @param id - The order (route parameter on the page)
 * @param embedded - Shown inside the answer window: smaller title, revisions are typed into the window's input
 * @param compact - Shown inside the chat panel (see above)
 * @param inlineRevise - Embedded in a window without its own input (shell window): the card takes the revision itself
 * @param revision - Changed by the window after each turn, so the card loads the order again
 * @param reviseRequested - Embedded only: the owner wants to revise; carries the current body, the window focuses its input
 * @param changed - The draft was released or discarded
 * @param openRequested - Compact only: the owner wants the full draft page; carries the order id
 */
import { HttpErrorResponse } from '@angular/common/http';
import { NgTemplateOutlet } from '@angular/common';
import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, inject, input, output, signal, untracked } from '@angular/core';
import { BackgroundRequestsService } from '../../../application/shared/background-requests.service';
import { KcRefuseHeldKeyDirective, kcReportUnsavedInput, kcShellShowsOneBar } from '@cogiart/common/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { KcElsewhereService, KcPageTitleComponent, KcSettingsCardComponent } from '@cogiart/common/frame';
import { filter, finalize, map, Observable, of, switchMap } from 'rxjs';
import { DraftsService } from '../../../application/drafts/drafts.service';
import { OrderFocusService } from '../../../application/orders/order-focus.service';
import { OrderPostingService } from '../../../application/orders/order-posting.service';
import { OrderChangesService } from '../../../application/orders/order-changes.service';
import { OrderOverviewStore } from '../../../application/orders/order-overview.store';
import { OrdersService } from '../../../application/orders/orders.service';
import { apiErrorKey, isStaleDraft, needsInsertedValuesConsent } from '../../../application/shared/api-error.helper';
import { DEFAULT_DOCUMENT_LANGUAGE } from '../../../domain/constants/document-languages.constants';
import { HttpStatus } from '../../../domain/constants/http-status.constants';
import { DRAFTS_URL, ORDER_QUERY_PARAMETER, WINDOW_URL } from '../../../domain/constants/app-paths.constants';
import { OWNER_TEXT_MAX_LENGTH } from '../../../domain/constants/order-limits.constants';
import { OFFER_TEMPLATE_KEY } from '../../../domain/constants/template-keys.constants';
import { displayName } from '../../../domain/helpers/display-name.helper';
import { formatMoney } from '../../../domain/helpers/money-format.helper';
import { shortHash } from '../../../domain/helpers/short-hash.helper';
import { Draft } from '../../../domain/models/orders/draft.interface';
import { OrderDetail } from '../../../domain/models/orders/order-detail.interface';
import { COMMAND_ICONS } from '../../shared/icon-command/command-icons.constants';
import { IconCommandDirective } from '../../shared/icon-command/icon-command.directive';
import { InsertedValuesConfirmComponent } from '../../shared/inserted-values-confirm/inserted-values-confirm.component';
import { ToastService } from '../../toast/toast.service';
import { DRAFT_STATE_KEYS } from '../drafts/draft-state-keys.constants';
import { DraftCardMode } from './draft-card-mode.type';
import { DraftPreviewComponent } from './draft-preview.component';
import { FORMAT_ICONS } from './format-icons.constants';
import { FORMAT_LABEL_KEYS } from './format-label-keys.constants';
import { MarkdownPreviewComponent } from './markdown-preview.component';
import { PlaceholderFillComponent } from './placeholder-fill.component';
import { PREVIEW_NOTE_KEYS } from './preview-note-keys.constants';
import { SlideOutlineComponent } from './slide-outline.component';
import { OrderSubjectPipe } from '../../shared/formats/order-subject.pipe';

const RELEASED_KEY = 'draft.released';
const DISCARDED_KEY = 'draft.discarded';
const REVISED_KEY = 'draft.revised';
const PLACEHOLDERS_FILLED_KEY = 'draft.placeholders-filled';

@Component({
  selector: 'app-draft-card',
  imports: [
    OrderSubjectPipe, KcRefuseHeldKeyDirective, 
    KcPageTitleComponent,
    KcSettingsCardComponent,
    TranslateModule,
    NgTemplateOutlet,
    FormsModule,
    RouterLink,
    FaIconComponent,
    IconCommandDirective,
    DraftPreviewComponent,
    MarkdownPreviewComponent,
    SlideOutlineComponent,
    PlaceholderFillComponent,
    InsertedValuesConfirmComponent,
  ],
  templateUrl: './draft-card.component.html',
  styleUrl: './draft-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DraftCardComponent {
  /** The client's one chat window refuses files; the order opened in the main window has the download. */
  readonly offersDownload = !kcShellShowsOneBar(inject(DOCUMENT).defaultView);
  private readonly orders = inject(OrdersService);
  private readonly drafts = inject(DraftsService);
  private readonly changes = inject(OrderChangesService);
  private readonly orderFocus = inject(OrderFocusService);
  private readonly posting = inject(OrderPostingService);
  private readonly background = inject(BackgroundRequestsService);
  private readonly toast = inject(ToastService);
  private readonly translate = inject(TranslateService);
  private readonly uiLanguage = toSignal(this.translate.onLangChange.pipe(map((change) => change.lang)), {
    initialValue: this.translate.currentLang,
  });

  readonly id = input.required<string>();
  readonly embedded = input(false);
  readonly compact = input(false);
  readonly inlineRevise = input(false);
  readonly revision = input(0);
  readonly reviseRequested = output<string>();
  readonly changed = output<void>();
  readonly openRequested = output<string>();
  readonly formatKeys = FORMAT_LABEL_KEYS;
  readonly formatIcons = FORMAT_ICONS;
  readonly previewNoteKeys = PREVIEW_NOTE_KEYS;
  readonly windowUrl = WINDOW_URL;
  readonly draftsUrl = DRAFTS_URL;
  readonly windowQuery = computed(() => ({ [ORDER_QUERY_PARAMETER]: this.id() }));
  readonly icons = COMMAND_ICONS;
  readonly stateKeys = DRAFT_STATE_KEYS;
  readonly textMaxLength = OWNER_TEXT_MAX_LENGTH;
  readonly order = signal<OrderDetail | null>(null);
  readonly draft = signal<Draft | null>(null);
  readonly mode = signal<DraftCardMode>('view');
  readonly revisionText = signal('');
  readonly revisionConsent = signal(false);
  readonly busy = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly loadErrorKey = signal<string | null>(null);
  readonly loaded = signal(false);
  readonly orderMissing = signal(false);

  /** True when the card draws nothing (a small card without a draft), so that what stands around it can step back. */
  readonly blank = computed(
    () => this.loaded() && !this.orderMissing() && this.loadErrorKey() === null && this.draft() === null && (this.embedded() || this.compact()),
  );
  readonly hash = computed(() => {
    const draft = this.draft();
    return draft ? shortHash(draft.sha256) : '';
  });
  readonly templateNameKey = computed(() => {
    const key = this.draft()?.templateKey;
    return key ? `templates.${key}.name` : null;
  });
  readonly total = computed(() => {
    const draft = this.draft();
    const fields = draft?.fields;
    if (draft?.templateKey !== OFFER_TEMPLATE_KEY || typeof fields?.total !== 'number') return null;
    if (fields.totalText) return `${fields.currency ?? ''} ${fields.totalText}`.trim();
    return formatMoney(fields.total, fields.currency ?? '', fields.language ?? DEFAULT_DOCUMENT_LANGUAGE);
  });
  readonly languageFallback = computed(() => {
    const code = this.draft()?.fields?.languageFallback;
    return code ? displayName(code, 'language', this.uiLanguage() || DEFAULT_DOCUMENT_LANGUAGE) : null;
  });
  readonly languageMismatch = computed(() => {
    const fields = this.draft()?.fields;
    if (!fields?.languageExpected || !fields.language) return null;
    const uiLanguage = this.uiLanguage() || DEFAULT_DOCUMENT_LANGUAGE;
    return {
      actual: displayName(fields.language, 'language', uiLanguage),
      expected: displayName(fields.languageExpected, 'language', uiLanguage),
    };
  });
  readonly sheetSize = computed(() => {
    const draft = this.draft();
    const sheets = draft?.fields?.sheets;
    if (draft?.format !== 'Xlsx' || !Array.isArray(sheets)) return null;
    return { sheets: sheets.length, rows: sheets.reduce((count, sheet) => count + (sheet.rows?.length ?? 0), 0) };
  });
  readonly slides = computed(() => {
    const draft = this.draft();
    const slides = draft?.fields?.slides;
    return draft?.format === 'Pptx' && Array.isArray(slides) ? slides : null;
  });
  readonly awaitingRelease = computed(() => this.draft()?.state === 'AwaitingRelease');
  readonly orderOpen = computed(() => this.order() !== null && this.order()?.state !== 'Released');
  readonly canRevise = computed(() => this.orderOpen() && this.draft() !== null);
  /** On the order page only: the window and the panel show the conversation themselves. */
  readonly openQuestion = computed(() => {
    const order = this.order();
    if (this.embedded() || this.compact() || order?.state !== 'AwaitingAnswer') return null;
    return order.messages.filter((message) => message.author === 'Dictor').at(-1)?.text ?? null;
  });
  readonly modelOrder = computed(() => !(this.order()?.verbatim ?? true));
  readonly openPlaceholders = computed<readonly string[]>(() => this.draft()?.placeholders ?? []);
  readonly hasPlaceholders = computed(() => this.openPlaceholders().length > 0);
  readonly revisionNeedsConsent = computed(() => this.modelOrder() && (this.draft()?.insertedValues ?? false) && !this.revisionConsent());

  private offeredRevision = '';
  private shownId: string | null = null;
  private orderGeneration = 0;

  constructor() {
    kcReportUnsavedInput({ input: () => this.mode() === 'revise' && this.revisionText() !== this.offeredRevision });
    effect(() => {
      const id = this.id();
      this.revision();
      untracked(() => {
        if (this.shownId !== id) this.forget();
        this.shownId = id;
        this.reload(id);
      });
    });
    effect(() => {
      const id = this.id();
      if (!untracked(this.embedded)) untracked(() => this.orderFocus.focus(id));
    });
    this.posting.touchedElsewhere.pipe(takeUntilDestroyed()).subscribe((orderId) => {
      if (orderId === this.id()) this.takeFromElsewhere();
    });
    if (inject(KcElsewhereService).inFrame) this.followList(inject(OrderOverviewStore));
  }

  /** Everything the card holds belongs to one order. */
  private forget(): void {
    this.orderGeneration++;
    this.order.set(null);
    this.draft.set(null);
    this.loaded.set(false);
    this.busy.set(false);
    this.cancel();
    this.revisionText.set('');
    this.offeredRevision = '';
  }

  private takeFromElsewhere(): void {
    const idle = !this.busy() && this.mode() === 'view';
    if (!this.embedded() && idle) this.background.run(() => this.reload(this.id()));
  }

  /** Inside a frame the bar is heard over the list of the server: this order changed there, so it is read again. */
  private followList(overview: OrderOverviewStore): void {
    let known: string | null = null;
    effect(() => {
      const id = this.id();
      const order = overview.orders()?.find((entry) => entry.id === id);
      if (order === undefined) return;
      const state = [id, order.state, order.currentRound, order.latestDraft?.id, order.latestDraft?.state, order.pendingQuestion].join();
      const changed = known !== null && known !== state;
      known = state;
      if (changed) untracked(() => this.takeFromElsewhere());
    });
  }

  release(): void {
    const draft = this.draft();
    if (!draft || this.busy()) return;
    if (this.hasPlaceholders() && this.mode() !== 'confirm-release') {
      this.errorKey.set(null);
      this.mode.set('confirm-release');
      return;
    }
    this.run(this.drafts.releaseAndDownload(draft), RELEASED_KEY, true);
  }

  confirmDespitePlaceholders(): void {
    if (this.mode() === 'confirm-release') this.release();
    else if (this.mode() === 'confirm-download') this.downloadFiling();
  }

  fillPlaceholders(values: Record<string, string>): void {
    const draft = this.draft();
    if (!draft || this.busy()) return;
    this.run(this.drafts.fillPlaceholders(draft, values), PLACEHOLDERS_FILLED_KEY, false);
  }

  startRevision(): void {
    const draft = this.draft();
    if (this.embedded() && !this.inlineRevise()) {
      this.reviseRequested.emit(draft?.body ?? '');
      return;
    }
    this.offeredRevision = !this.modelOrder() && draft ? draft.body : '';
    this.revisionText.set(this.offeredRevision);
    this.errorKey.set(null);
    this.mode.set(this.revisionNeedsConsent() ? 'confirm-revise' : 'revise');
  }

  confirmRevision(): void {
    this.revisionConsent.set(true);
    this.mode.set('revise');
  }

  sendRevision(event: Event): void {
    event.preventDefault();
    const order = this.order();
    if (!order || this.busy()) return;
    if (this.revisionText().trim() === '') {
      this.errorKey.set('errors.empty-text');
      return;
    }
    this.run(this.orders.revise(order.id, this.revisionText(), this.revisionConsent()), REVISED_KEY, false);
  }

  askDiscard(): void {
    this.errorKey.set(null);
    this.mode.set('confirm-discard');
  }

  discard(): void {
    const draft = this.draft();
    if (!draft || this.busy()) return;
    this.run(this.drafts.discard(draft.id), DISCARDED_KEY, true);
  }

  cancel(): void {
    this.mode.set('view');
    this.revisionConsent.set(false);
    this.errorKey.set(null);
  }

  downloadFiling(): void {
    const filingId = this.draft()?.filingId;
    if (!filingId) return;
    if (this.hasPlaceholders() && this.mode() !== 'confirm-download') {
      this.mode.set('confirm-download');
      return;
    }
    this.mode.set('view');
    this.drafts.downloadFiling(filingId);
  }

  private run(action: Observable<unknown>, doneKey: string, notify: boolean): void {
    this.busy.set(true);
    this.errorKey.set(null);
    let done = false;
    const generation = this.orderGeneration;
    const stillShown = (): boolean => generation === this.orderGeneration;
    const release = (): void => {
      if (stillShown()) this.busy.set(false);
    };
    action.pipe(finalize(release)).subscribe({
      next: () => {
        done = true;
        this.toast.showSuccess(this.translate.instant(doneKey));
        if (stillShown()) {
          this.mode.set('view');
          this.reload(this.id());
        }
        this.changes.notify();
        if (notify) this.changed.emit();
      },
      error: (error: unknown) => {
        if (!stillShown()) {
          this.toast.showError(this.translate.instant(apiErrorKey(error)));
          return;
        }
        if (needsInsertedValuesConsent(error)) {
          this.revisionConsent.set(false);
          this.mode.set('confirm-revise');
          return;
        }
        this.errorKey.set(apiErrorKey(error));
        if (isStaleDraft(error)) this.reload(this.id());
      },
      complete: () => {
        if (done || !stillShown()) return;
        this.mode.set('view');
        this.reload(this.id());
      },
    });
  }

  private reload(orderId: string): void {
    this.loadErrorKey.set(null);
    this.orderMissing.set(false);
    this.revisionConsent.set(false);
    const carried = this.background.carry();
    const generation = this.orderGeneration;
    const stillShown = (): boolean => generation === this.orderGeneration;
    this.orders
      .get(orderId)
      .pipe(
        filter(stillShown),
        switchMap((order) => {
          this.order.set(order);
          const latest = [...order.drafts].sort((first, second) => second.round - first.round)[0];
          return latest ? carried(this.drafts.get(latest.id)) : of(null);
        }),
      )
      .subscribe({
        next: (draft) => {
          if (!stillShown()) return;
          this.draft.set(draft);
          this.loaded.set(true);
        },
        error: (error: unknown) => {
          if (!stillShown()) return;
          if (error instanceof HttpErrorResponse && error.status === HttpStatus.NOT_FOUND) this.orderMissing.set(true);
          else this.loadErrorKey.set(apiErrorKey(error));
        },
      });
  }
}
