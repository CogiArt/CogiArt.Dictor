// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The attachment commands of the input bar, projected next to the field of the frame: the paperclip with the number of attached files
 * (their names in its tooltip), one command to remove them all and the inline refusal of a file the API would also refuse (type, size,
 * count). It checks and holds the files; the bar decides where a drop lands and puts the focus back into its field when asked.
 * Files are picked with the paperclip or dropped on the bar; a drop that carries text is left to the field.
 * @param files - Two-way: the attached files (the page clears them after the order went through)
 * @param takesAttachments - Whether the order takes attachments (not for a text taken as written)
 * @param busy - Disables the commands while an order is on its way
 * @param showName - The refusal names the file in its line, not only in its tooltip
 * @param focusRequested - The field should get the focus back (after files were added or removed)
 */
import { ChangeDetectionStrategy, Component, computed, ElementRef, input, model, output, signal, viewChild } from '@angular/core';
import { KcRefuseHeldKeyDirective } from '@cogiart/common/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faPaperclip } from '@fortawesome/free-solid-svg-icons';
import { TranslateModule } from '@ngx-translate/core';
import { ATTACHMENT_ACCEPT } from '../../../domain/constants/attachment-limits.constants';
import { addAttachments } from '../../../domain/helpers/attachment-check.helper';
import { COMMAND_ICONS } from '../icon-command/command-icons.constants';
import { IconCommandDirective } from '../icon-command/icon-command.directive';

const FILES_TYPE = 'Files';
const TEXT_TYPE = 'text/plain';
const NAME_SEPARATOR = '\n';
const NEEDS_MODEL_KEY = 'window.attach-needs-model';

@Component({
  selector: 'app-bar-attachments',
  imports: [KcRefuseHeldKeyDirective, TranslateModule, FaIconComponent, IconCommandDirective],
  templateUrl: './bar-attachments.component.html',
  styleUrl: './bar-attachments.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BarAttachmentsComponent {
  readonly files = model<readonly File[]>([]);
  readonly takesAttachments = input(true);
  readonly busy = input(false);
  readonly showName = input(false);
  readonly focusRequested = output<void>();

  readonly accept = ATTACHMENT_ACCEPT;
  readonly attachIcon = faPaperclip;
  readonly detachIcon = COMMAND_ICONS.detach;
  readonly attachError = signal<{ readonly key: string; readonly name: string } | null>(null);

  readonly canAttach = computed(() => !this.busy() && this.takesAttachments());
  readonly attachLabelKey = computed(() => (this.takesAttachments() ? 'window.attach' : NEEDS_MODEL_KEY));
  readonly fileNames = computed(() => this.files().map((file) => file.name).join(NAME_SEPARATOR));

  private readonly picker = viewChild<ElementRef<HTMLInputElement>>('picker');

  openPicker(): void {
    if (this.canAttach()) this.picker()?.nativeElement.click();
  }

  onPicked(event: Event): void {
    const element = event.target as HTMLInputElement;
    this.add([...(element.files ?? [])]);
    element.value = '';
  }

  removeAll(): void {
    this.files.set([]);
    this.attachError.set(null);
    this.focusRequested.emit();
  }

  /** Says why attached files were just taken away. */
  refuse(): void {
    this.attachError.set({ key: NEEDS_MODEL_KEY, name: '' });
  }

  clearError(): void {
    this.attachError.set(null);
  }

  onDragOver(event: DragEvent): void {
    if (!this.takesFiles(event)) return;
    event.preventDefault();
    if (event.dataTransfer) event.dataTransfer.dropEffect = this.canAttach() ? 'copy' : 'none';
  }

  onDrop(event: DragEvent): void {
    if (!this.takesFiles(event)) return;
    event.preventDefault();
    this.take([...(event.dataTransfer?.files ?? [])]);
  }

  /** Files dropped on the bar, here or on a bar drawn elsewhere for it. */
  take(files: readonly File[]): void {
    if (this.canAttach()) this.add(files);
    else this.attachError.set({ key: NEEDS_MODEL_KEY, name: '' });
  }

  private add(added: readonly File[]): void {
    if (added.length === 0) return;
    const check = addAttachments(this.files(), added);
    this.files.set(check.accepted);
    this.attachError.set(check.errorKey === null ? null : { key: check.errorKey, name: check.fileName });
    this.focusRequested.emit();
  }

  private takesFiles(event: DragEvent): boolean {
    const types = event.dataTransfer?.types ?? [];
    return types.includes(FILES_TYPE) && !types.includes(TEXT_TYPE);
  }
}
