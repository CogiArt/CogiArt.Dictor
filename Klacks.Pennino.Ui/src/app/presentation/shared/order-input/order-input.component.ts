// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The input area of an order, shared by the answer window /w and the input bar /bar: one text field, the send command
 * (Ctrl+Enter in the text area; Enter in the one-line bar layout), the switch "take the text exactly as written" with the choice of the
 * format (shown when it is on or no model is set up, because then the text is always taken as written), the microphone (not ready
 * yet) and the paperclip. The paperclip opens the file picker; files can also be dropped onto the area. Attachments go only with a
 * model order (Pennino reads their text and gives it to the model as data); they are checked here as the API checks them (PDF, DOCX,
 * TXT, MD; 10 MB each; 5 at most) and a refusal is shown inline with the file name. Turning on "take the text exactly as written"
 * removes attached files and says why. The full layout lists them as chips (name, size,
 * remove); the one-line bar shows only their number on the paperclip, the names in its tooltip and one command to remove them all. It
 * only emits the order; posting it is the job of the page.
 * @param layout - "full" (answer window) or "bar" (one line, no switch and no format choice, focused when it appears)
 * @param text - Two-way: the typed text (the page clears it after the order went through)
 * @param files - Two-way: the attached files (the page clears them after the order went through)
 * @param templates - The document templates; those that allow verbatim text form the format choice
 * @param modelConfigured - Whether a model is set up; without one every order is taken as written and takes no attachments
 * @param busy - Disables the area while an order is on its way
 * @param revising - The text is the next message of an open order, so the switch and the format choice are hidden
 * @param revisingVerbatim - The open order is verbatim: the text replaces the whole body (says so in the placeholder), no attachments
 * @param submitted - The order to post: text, verbatim, the chosen template (null when the model chooses) and the files
 */
import { afterNextRender, ChangeDetectionStrategy, Component, computed, effect, ElementRef, input, model, output, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faMicrophone, faPaperclip, faPaperPlane } from '@fortawesome/free-solid-svg-icons';
import { TranslateModule } from '@ngx-translate/core';
import { ATTACHMENT_ACCEPT } from '../../../domain/constants/attachment-limits.constants';
import { OWNER_TEXT_MAX_LENGTH } from '../../../domain/constants/order-limits.constants';
import { addAttachments } from '../../../domain/helpers/attachment-check.helper';
import { fileSizeLabel } from '../../../domain/helpers/file-size.helper';
import { DocumentTemplate } from '../../../domain/models/orders/document-template.interface';
import { OrderInput } from '../../../domain/models/orders/order-input.interface';
import { COMMAND_ICONS } from '../icon-command/command-icons.constants';
import { IconCommandDirective } from '../icon-command/icon-command.directive';
import { OrderInputLayout } from './order-input-layout.type';

const FILES_TYPE = 'Files';
const NAME_SEPARATOR = '\n';

@Component({
  selector: 'app-order-input',
  imports: [TranslateModule, FormsModule, FaIconComponent, IconCommandDirective],
  templateUrl: './order-input.component.html',
  styleUrl: './order-input.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[class.order-input-dragging]': 'dragging()',
    '(dragover)': 'onDragOver($event)',
    '(dragleave)': 'onDragLeave()',
    '(drop)': 'onDrop($event)',
  },
})
export class OrderInputComponent {
  readonly layout = input<OrderInputLayout>('full');
  readonly text = model('');
  readonly files = model<readonly File[]>([]);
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
  readonly detachIcon = COMMAND_ICONS.detach;
  readonly textMaxLength = OWNER_TEXT_MAX_LENGTH;
  readonly accept = ATTACHMENT_ACCEPT;
  readonly sizeLabel = fileSizeLabel;
  readonly verbatimChosen = signal(false);
  readonly templateKey = signal('');
  readonly attachError = signal<{ readonly key: string; readonly name: string } | null>(null);
  readonly dragging = signal(false);

  readonly verbatimTemplates = computed(() => this.templates().filter((template) => template.verbatimAllowed));
  readonly verbatim = computed(() => this.verbatimChosen() || !this.modelConfigured());
  readonly bar = computed(() => this.layout() === 'bar');
  readonly showFormat = computed(() => !this.bar() && !this.revising() && this.verbatim());
  readonly canSend = computed(() => !this.busy() && this.text().trim() !== '');
  readonly takesAttachments = computed(() => (this.revising() ? !this.revisingVerbatim() : !this.verbatim()));
  readonly canAttach = computed(() => !this.busy() && this.takesAttachments());
  readonly attachLabelKey = computed(() => (this.takesAttachments() ? 'window.attach' : 'window.attach-needs-model'));
  readonly fileNames = computed(() => this.files().map((file) => file.name).join(NAME_SEPARATOR));

  private readonly field = viewChild<ElementRef<HTMLTextAreaElement | HTMLInputElement>>('field');
  private readonly picker = viewChild<ElementRef<HTMLInputElement>>('picker');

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
    this.attachError.set(null);
    this.submitted.emit({
      text: this.text(),
      verbatim,
      templateKey: verbatim ? this.templateKey() : null,
      files: this.takesAttachments() ? this.files() : [],
    });
  }

  chooseVerbatim(chosen: boolean): void {
    this.verbatimChosen.set(chosen);
    if (chosen && this.files().length > 0) {
      this.files.set([]);
      this.attachError.set({ key: 'window.attach-needs-model', name: '' });
    }
  }

  openPicker(): void {
    if (this.canAttach()) this.picker()?.nativeElement.click();
  }

  onPicked(event: Event): void {
    const element = event.target as HTMLInputElement;
    this.add([...(element.files ?? [])]);
    element.value = '';
  }

  remove(file: File): void {
    this.files.update((files) => files.filter((current) => current !== file));
    this.attachError.set(null);
  }

  removeAll(): void {
    this.files.set([]);
    this.attachError.set(null);
    this.focus();
  }

  onDragOver(event: DragEvent): void {
    if (!this.carriesFiles(event)) return;
    event.preventDefault();
    if (event.dataTransfer) event.dataTransfer.dropEffect = this.canAttach() ? 'copy' : 'none';
    this.dragging.set(this.canAttach());
  }

  onDragLeave(): void {
    this.dragging.set(false);
  }

  onDrop(event: DragEvent): void {
    if (!this.carriesFiles(event)) return;
    event.preventDefault();
    this.dragging.set(false);
    if (this.canAttach()) this.add([...(event.dataTransfer?.files ?? [])]);
    else this.attachError.set({ key: 'window.attach-needs-model', name: '' });
  }

  private add(added: readonly File[]): void {
    if (added.length === 0) return;
    const check = addAttachments(this.files(), added);
    this.files.set(check.accepted);
    this.attachError.set(check.errorKey === null ? null : { key: check.errorKey, name: check.fileName });
    this.focus();
  }

  private carriesFiles(event: DragEvent): boolean {
    return event.dataTransfer?.types.includes(FILES_TYPE) ?? false;
  }
}
