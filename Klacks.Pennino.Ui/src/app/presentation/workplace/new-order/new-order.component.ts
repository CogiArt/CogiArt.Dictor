// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The order form: template, sender (remembered in the browser), recipient, place, subject, salutation, closing, signature and the
 * owner's text (Markdown dialect, with a short cheat sheet). The switch "let the model write" is off and disabled while no model is
 * configured (with a link to the settings); switched on, a note says that the text and the fields go to the model in clear.
 * Sending waits for the whole draft (up to 120 s with a model) and then opens its draft card; a refusal shows its message.
 */
import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { finalize } from 'rxjs';
import { OrdersService } from '../../../application/orders/orders.service';
import { SenderMemoryService } from '../../../application/preferences/sender-memory.service';
import { LlmSettingsService } from '../../../application/settings/llm-settings.service';
import { apiErrorKey } from '../../../application/shared/api-error.helper';
import { ORDERS_URL, SETTINGS_URL } from '../../../domain/constants/app-paths.constants';
import { FIELD_MAX_LENGTH, OWNER_TEXT_MAX_LENGTH } from '../../../domain/constants/order-limits.constants';
import { LetterTemplate } from '../../../domain/models/orders/letter-template.interface';
import { MARKDOWN_CHEAT_SHEET_KEYS } from './markdown-cheat-sheet.constants';

const EMPTY_TEXT_KEY = 'errors.empty-text';

@Component({
  selector: 'app-new-order',
  imports: [TranslateModule, FormsModule, RouterLink],
  templateUrl: './new-order.component.html',
  styleUrl: './new-order.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NewOrderComponent implements OnInit {
  private readonly orders = inject(OrdersService);
  private readonly llmSettings = inject(LlmSettingsService);
  private readonly senderMemory = inject(SenderMemoryService);
  private readonly router = inject(Router);

  readonly settingsUrl = SETTINGS_URL;
  readonly fieldMaxLength = FIELD_MAX_LENGTH;
  readonly textMaxLength = OWNER_TEXT_MAX_LENGTH;
  readonly cheatSheetKeys = MARKDOWN_CHEAT_SHEET_KEYS;

  readonly templates = signal<LetterTemplate[]>([]);
  readonly templateKey = signal('');
  readonly sender = signal(this.senderMemory.read());
  readonly recipient = signal('');
  readonly place = signal('');
  readonly subject = signal('');
  readonly salutation = signal('');
  readonly closing = signal('');
  readonly signature = signal('');
  readonly text = signal('');
  readonly useModel = signal(false);
  readonly modelConfigured = signal(false);
  readonly busy = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly textLength = computed(() => this.text().length);

  ngOnInit(): void {
    this.orders.templates().subscribe({
      next: (templates) => {
        this.templates.set(templates);
        if (templates.length > 0 && this.templateKey() === '') this.templateKey.set(templates[0].key);
      },
      error: (error: unknown) => this.errorKey.set(apiErrorKey(error)),
    });
    this.llmSettings.get().subscribe({
      next: (settings) => this.modelConfigured.set(settings.configured),
      error: () => this.modelConfigured.set(false),
    });
  }

  submit(event: Event): void {
    event.preventDefault();
    if (this.busy()) return;
    if (this.text().trim() === '') {
      this.errorKey.set(EMPTY_TEXT_KEY);
      return;
    }
    this.busy.set(true);
    this.errorKey.set(null);
    this.senderMemory.remember(this.sender());
    this.orders
      .create({
        templateKey: this.templateKey(),
        subject: this.subject(),
        sender: this.sender(),
        recipient: this.recipient(),
        place: this.place(),
        salutation: this.salutation(),
        closing: this.closing(),
        signature: this.signature(),
        useModel: this.useModel() && this.modelConfigured(),
        text: this.text(),
      })
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: (draft) => void this.router.navigate([ORDERS_URL, draft.orderId]),
        error: (error: unknown) => this.errorKey.set(apiErrorKey(error)),
      });
  }
}
