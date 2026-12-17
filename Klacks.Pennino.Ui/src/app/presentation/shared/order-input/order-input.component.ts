// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The input area of an order, shared by the answer window /w and the input bar /bar: one text field, the send command
 * (Ctrl+Enter in the text area; Enter in the one-line bar layout), the switch "take the text exactly as written" with the choice of the format (shown when it is on or no model
 * is set up, because then the text is always taken as written), and the microphone and paperclip, visible but not ready yet. It
 * only emits the order; posting it is the job of the page.
 * @param layout - "full" (answer window) or "bar" (one line, no switch and no format choice, focused when it appears)
 * @param text - Two-way: the typed text (the page clears it after the order went through)
 * @param templates - The document templates; those that allow verbatim text form the format choice
 * @param modelConfigured - Whether a model is set up; without one every order is taken as written
 * @param busy - Disables the area while an order is on its way
 * @param revising - The text is the next message of an open order, so the switch and the format choice are hidden
 * @param revisingVerbatim - The open order is verbatim: the text replaces the whole body (says so in the placeholder)
 * @param submitted - The order to post: text, verbatim and the chosen template (null when the model chooses)
 */
import { afterNextRender, ChangeDetectionStrategy, Component, computed, effect, ElementRef, input, model, output, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faMicrophone, faPaperclip, faPaperPlane } from '@fortawesome/free-solid-svg-icons';
import { TranslateModule } from '@ngx-translate/core';
import { OWNER_TEXT_MAX_LENGTH } from '../../../domain/constants/order-limits.constants';
import { DocumentTemplate } from '../../../domain/models/orders/document-template.interface';
import { OrderInput } from '../../../domain/models/orders/order-input.interface';
import { IconCommandDirective } from '../icon-command/icon-command.directive';
import { OrderInputLayout } from './order-input-layout.type';

@Component({
  selector: 'app-order-input',
  imports: [TranslateModule, FormsModule, FaIconComponent, IconCommandDirective],
  templateUrl: './order-input.component.html',
  styleUrl: './order-input.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OrderInputComponent {
  readonly layout = input<OrderInputLayout>('full');
  readonly text = model('');
  readonly templates = input<readonly DocumentTemplate[]>([]);
  readonly modelConfigured = input(false);
  readonly busy = input(false);
  readonly revising = input(false);
  readonly revisingVerbatim = input(false);
  readonly placeholderKey = computed(() =>
    this.revisingVerbatim() ? 'window.placeholder-revise-verbatim' : this.revising() ? 'window.placeholder-revise' : 'window.placeholder',
  );
  readonly submitted = output<OrderInput>();

  readonly sendIcon = faPaperPlane;
  readonly micIcon = faMicrophone;
  readonly attachIcon = faPaperclip;
  readonly textMaxLength = OWNER_TEXT_MAX_LENGTH;
  readonly verbatimChosen = signal(false);
  readonly templateKey = signal('');

  readonly verbatimTemplates = computed(() => this.templates().filter((template) => template.verbatimAllowed));
  readonly verbatim = computed(() => this.verbatimChosen() || !this.modelConfigured());
  readonly bar = computed(() => this.layout() === 'bar');
  readonly showFormat = computed(() => !this.bar() && !this.revising() && this.verbatim());
  readonly canSend = computed(() => !this.busy() && this.text().trim() !== '');

  private readonly field = viewChild<ElementRef<HTMLTextAreaElement | HTMLInputElement>>('field');

  constructor() {
    afterNextRender(() => {
      if (this.bar()) this.focus();
    });
    effect(() => {
      const first = this.verbatimTemplates()[0];
      if (first && !this.verbatimTemplates().some((template) => template.key === this.templateKey())) this.templateKey.set(first.key);
    });
  }

  focus(): void {
    this.field()?.nativeElement.focus();
  }

  onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Enter' && (event.ctrlKey || event.metaKey || this.bar())) this.send(event);
  }

  send(event: Event): void {
    event.preventDefault();
    if (!this.canSend()) return;
    const verbatim = !this.revising() && this.verbatim();
    this.submitted.emit({ text: this.text(), verbatim, templateKey: verbatim ? this.templateKey() : null });
  }
}
