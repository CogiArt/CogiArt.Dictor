// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The simple input for a new order on the first page in a plain browser: the shared order input, the progress while Dictor works and
 * the lines about where the text goes. After the order is accepted, Dictor's question is read aloud (only when spoken replies are
 * on) and the conversation /w of the order opens, which shows the question or the draft. A refusal is shown here and the text stays.
 */
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { BackgroundRequestsService } from '../../../application/shared/background-requests.service';
import { toSignal } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { kcReportUnsavedInput } from '@cogiart/common/core';
import { SpeechOutputController } from '@cogiart/common/speech';
import { finalize, interval, Subscription } from 'rxjs';
import { OrderPostingService } from '../../../application/orders/order-posting.service';
import { OrdersService } from '../../../application/orders/orders.service';
import { WritingModelService } from '../../../application/settings/writing-model.service';
import { apiErrorKey, refusedFileName } from '../../../application/shared/api-error.helper';
import { ORDER_QUERY_PARAMETER, WINDOW_URL } from '../../../domain/constants/app-paths.constants';
import { DocumentTemplate } from '../../../domain/models/orders/document-template.interface';
import { OrderInput } from '../../../domain/models/orders/order-input.interface';
import { OrderInputComponent } from '../order-input/order-input.component';
import { OrderPrivacyComponent } from '../order-privacy/order-privacy.component';

const SECOND_MS = 1000;

@Component({
  selector: 'app-new-order',
  imports: [TranslateModule, OrderInputComponent, OrderPrivacyComponent],
  templateUrl: './new-order.component.html',
  styleUrl: './new-order.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(window:focus)': 'onWindowFocus()',
  },
})
export class NewOrderComponent implements OnInit {
  private readonly orders = inject(OrdersService);
  private readonly posting = inject(OrderPostingService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly background = inject(BackgroundRequestsService);

  readonly voice = inject(SpeechOutputController);

  readonly templates = signal<DocumentTemplate[]>([]);
  readonly settings = toSignal(inject(WritingModelService).get(), { initialValue: null });
  readonly modelConfigured = computed(() => this.settings()?.configured ?? false);
  readonly text = signal('');
  readonly files = signal<readonly File[]>([]);
  readonly busy = signal(false);
  readonly elapsed = signal(0);
  readonly errorKey = signal<string | null>(null);
  readonly errorName = signal<string | null>(null);

  private timer: Subscription | null = null;

  constructor() {
    kcReportUnsavedInput({ input: () => this.text().trim() !== '' || this.files().length > 0 });
    this.destroyRef.onDestroy(() => this.timer?.unsubscribe());
  }

  ngOnInit(): void {
    this.voice.refresh();
    this.orders.templates().subscribe({
      next: (templates) => this.templates.set(templates),
      error: (error: unknown) => this.errorKey.set(apiErrorKey(error)),
    });
  }

  submit(order: OrderInput): void {
    if (this.busy()) return;
    this.voice.prepare();
    this.start();
    this.posting
      .post(order)
      .pipe(finalize(() => this.stop()))
      .subscribe({
        next: (result) => {
          this.speakQuestion(result.question);
          this.text.set('');
          this.files.set([]);
          void this.router.navigate([WINDOW_URL], { queryParams: { [ORDER_QUERY_PARAMETER]: result.orderId } });
        },
        error: (error: unknown) => {
          this.voice.answer({ kind: 'cancel' });
          this.errorKey.set(apiErrorKey(error));
          this.errorName.set(refusedFileName(error));
        },
      });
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
  }

  onWindowFocus(): void {
    this.background.run(() => this.voice.refresh());
  }
}
