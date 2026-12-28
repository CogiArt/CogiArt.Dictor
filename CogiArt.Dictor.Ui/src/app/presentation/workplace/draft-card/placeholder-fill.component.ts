// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The open placeholders of a draft (Auditus pseudonyms such as NAME-0001): a warning with their number and, while the draft can still
 * change, one input per placeholder labelled with the placeholder itself. "Einsetzen" emits the typed values (trimmed, empty ones left
 * out). The values live only in this form: when the list of placeholders of the order changes (a filled draft comes back with fewer, a
 * new round makes a new draft), a value stays while its placeholder is still listed; another order starts empty. They are never stored
 * in the browser (no autocomplete) and never logged.
 * @param orderId - The order of the draft; typed values belong to it
 * @param placeholders - The open placeholders of the draft, in the order of their first appearance
 * @param editable - The draft awaits release, so values can be filled in; false shows the warning only
 * @param busy - A command of the card runs; the form is disabled
 * @param fill - The typed values per placeholder
 */
import { ChangeDetectionStrategy, Component, computed, effect, input, output, signal, untracked } from '@angular/core';
import { kcReportUnsavedInput } from '@cogiart/common/core';
import { FormsModule } from '@angular/forms';
import { TranslateModule } from '@ngx-translate/core';
import { PLACEHOLDER_VALUE_MAX_LENGTH } from '../../../domain/constants/order-limits.constants';

const INPUT_ID_PREFIX = 'placeholder-value-';

@Component({
  selector: 'app-placeholder-fill',
  imports: [TranslateModule, FormsModule],
  templateUrl: './placeholder-fill.component.html',
  styleUrl: './placeholder-fill.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PlaceholderFillComponent {
  readonly orderId = input.required<string>();
  readonly placeholders = input.required<readonly string[]>();
  readonly editable = input(true);
  readonly busy = input(false);
  readonly fill = output<Record<string, string>>();
  readonly valueMaxLength = PLACEHOLDER_VALUE_MAX_LENGTH;
  readonly values = signal<Readonly<Record<string, string>>>({});
  readonly filled = computed(() =>
    Object.fromEntries(
      Object.entries(this.values())
        .map(([placeholder, value]) => [placeholder, value.trim()] as const)
        .filter(([placeholder, value]) => value !== '' && this.placeholders().includes(placeholder)),
    ),
  );
  readonly hasValue = computed(() => Object.keys(this.filled()).length > 0);

  constructor() {
    kcReportUnsavedInput({ input: () => this.hasValue() });
    effect(() => {
      this.orderId();
      untracked(() => this.values.set({}));
    });
    effect(() => {
      const open = this.placeholders();
      untracked(() => this.values.update((values) => Object.fromEntries(Object.entries(values).filter(([name]) => open.includes(name)))));
    });
  }

  inputId(index: number): string {
    return `${INPUT_ID_PREFIX}${index}`;
  }

  valueOf(placeholder: string): string {
    return this.values()[placeholder] ?? '';
  }

  setValue(placeholder: string, value: string): void {
    this.values.update((current) => ({ ...current, [placeholder]: value }));
  }

  submit(event: Event): void {
    event.preventDefault();
    if (this.busy() || !this.hasValue()) return;
    this.fill.emit({ ...this.filled() });
  }
}
