// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The draft card of an order (route /orders/:id): the current draft with its page preview (or the banner "no preview"), the note
 * that the preview is not Word, the start of its SHA-256, the warning of a model answer that could not be used, and the commands as
 * icons: release (sends the shown SHA-256, then downloads the filed file), revise (a new text or a change request, which makes the
 * next round) and discard (after an in-page confirm). A released order offers the download of its filing; a discarded or replaced
 * draft of an open order offers a revision. A round conflict reloads the order.
 * @param id - Route parameter: the order
 */
import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { EMPTY, finalize, Observable, switchMap } from 'rxjs';
import { DraftsService } from '../../../application/drafts/drafts.service';
import { OrdersService } from '../../../application/orders/orders.service';
import { apiErrorKey, isRoundConflict } from '../../../application/shared/api-error.helper';
import { OWNER_TEXT_MAX_LENGTH } from '../../../domain/constants/order-limits.constants';
import { shortHash } from '../../../domain/helpers/short-hash.helper';
import { Draft } from '../../../domain/models/orders/draft.interface';
import { OrderDetail } from '../../../domain/models/orders/order-detail.interface';
import { COMMAND_ICONS } from '../../shared/icon-command/command-icons.constants';
import { IconCommandDirective } from '../../shared/icon-command/icon-command.directive';
import { ToastService } from '../../toast/toast.service';
import { DRAFT_STATE_KEYS } from '../drafts/draft-state-keys.constants';
import { COMPOSE_WARNING_KEYS } from './compose-warning-keys.constants';
import { DraftCardMode } from './draft-card-mode.type';
import { DraftPreviewComponent } from './draft-preview.component';

const RELEASED_KEY = 'draft.released';
const DISCARDED_KEY = 'draft.discarded';
const REVISED_KEY = 'draft.revised';

@Component({
  selector: 'app-draft-card',
  imports: [TranslateModule, FormsModule, FaIconComponent, IconCommandDirective, DraftPreviewComponent],
  templateUrl: './draft-card.component.html',
  styleUrl: './draft-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DraftCardComponent {
  private readonly orders = inject(OrdersService);
  private readonly drafts = inject(DraftsService);
  private readonly toast = inject(ToastService);
  private readonly translate = inject(TranslateService);

  readonly id = input.required<string>();
  readonly icons = COMMAND_ICONS;
  readonly stateKeys = DRAFT_STATE_KEYS;
  readonly textMaxLength = OWNER_TEXT_MAX_LENGTH;
  readonly order = signal<OrderDetail | null>(null);
  readonly draft = signal<Draft | null>(null);
  readonly mode = signal<DraftCardMode>('view');
  readonly revisionText = signal('');
  readonly busy = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly loadErrorKey = signal<string | null>(null);

  readonly hash = computed(() => {
    const draft = this.draft();
    return draft ? shortHash(draft.sha256) : '';
  });
  readonly warningKey = computed(() => {
    const warning = this.draft()?.composeWarning;
    return warning && warning !== 'None' ? COMPOSE_WARNING_KEYS[warning] : null;
  });
  readonly awaitingRelease = computed(() => this.draft()?.state === 'AwaitingRelease');
  readonly orderOpen = computed(() => this.order()?.state === 'Open');
  readonly canRevise = computed(() => this.orderOpen() && this.draft() !== null);
  readonly modelOrder = computed(() => this.order()?.useModel ?? false);

  constructor() {
    effect(() => {
      const id = this.id();
      untracked(() => this.reload(id));
    });
  }

  release(): void {
    const draft = this.draft();
    if (!draft || this.busy()) return;
    this.run(this.drafts.releaseAndDownload(draft), RELEASED_KEY);
  }

  startRevision(): void {
    const draft = this.draft();
    this.revisionText.set(!this.modelOrder() && draft ? draft.body : '');
    this.errorKey.set(null);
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
    this.run(this.orders.revise(order.id, this.revisionText()), REVISED_KEY);
  }

  askDiscard(): void {
    this.errorKey.set(null);
    this.mode.set('confirm-discard');
  }

  discard(): void {
    const draft = this.draft();
    if (!draft || this.busy()) return;
    this.run(this.drafts.discard(draft.id), DISCARDED_KEY);
  }

  cancel(): void {
    this.mode.set('view');
    this.errorKey.set(null);
  }

  downloadFiling(): void {
    const filingId = this.draft()?.filingId;
    if (filingId) this.drafts.downloadFiling(filingId);
  }

  private run(action: Observable<unknown>, doneKey: string): void {
    this.busy.set(true);
    this.errorKey.set(null);
    action.pipe(finalize(() => this.busy.set(false))).subscribe({
      next: () => {
        this.toast.showSuccess(this.translate.instant(doneKey));
        this.mode.set('view');
        this.reload(this.id());
      },
      error: (error: unknown) => {
        this.errorKey.set(apiErrorKey(error));
        if (isRoundConflict(error)) this.reload(this.id());
      },
    });
  }

  private reload(orderId: string): void {
    this.loadErrorKey.set(null);
    this.orders
      .get(orderId)
      .pipe(
        switchMap((order) => {
          this.order.set(order);
          const latest = [...order.drafts].sort((first, second) => second.round - first.round)[0];
          return latest ? this.drafts.get(latest.id) : EMPTY;
        }),
      )
      .subscribe({
        next: (draft) => this.draft.set(draft),
        error: (error: unknown) => this.loadErrorKey.set(apiErrorKey(error)),
      });
  }
}
