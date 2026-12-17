// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * In-page dialog of the settings card "External AI tools (MCP)" that creates a key and shows it once. The form asks for the name
 * (1 to 60 characters) and for what the tool sees: only the orders created with this key (the default) or all orders, which sends
 * every order text the tool reads to the tool's provider. One request creates the key; a refusal is said in words and the form
 * stays. The key comes back in the answer only; the dialog holds it in plainKey, shows it as the text of one element with a copy
 * command and says it is never shown again. plainKey is set to null when the dialog closes and when it is destroyed, and is never
 * handed to the card, a service, the storage, the address, a toast or the log (mcp-plain-key.guard.spec.ts holds this). The card
 * reloads its list on keyCreated, which carries nothing.
 * @param label - The typed name of the key
 * @param visibility - What the tool sees: OwnOrders (default) or AllOrders
 * @param busy - The create request is open
 * @param errorKey - i18n key of the refusal; null when there is none
 * @param plainKey - The created key, shown once; null before it is created and after the dialog is closed
 * @param copyState - Whether the last copy of the key worked
 */
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { TranslateModule } from '@ngx-translate/core';
import { finalize } from 'rxjs';
import { McpKeysService } from '../../../application/mcp/mcp-keys.service';
import { apiErrorKey } from '../../../application/shared/api-error.helper';
import {
  MCP_KEY_LABEL_MAX_LENGTH,
  MCP_KEY_LIFETIME_DAYS,
  MCP_MAX_ACTIVE_KEYS,
  McpVisibilityValue,
} from '../../../domain/constants/mcp.constants';
import { McpKeyCreated } from '../../../domain/models/mcp/mcp-key-created.interface';
import { McpVisibility } from '../../../domain/models/mcp/mcp-visibility.type';
import { CopyState } from '../../shared/clipboard/copy-state.type';
import { copyText } from '../../shared/clipboard/copy-text.helper';
import { COMMAND_ICONS } from '../../shared/icon-command/command-icons.constants';
import { IconCommandDirective } from '../../shared/icon-command/icon-command.directive';

@Component({
  selector: 'app-mcp-key-dialog',
  imports: [TranslateModule, FaIconComponent, IconCommandDirective],
  templateUrl: './mcp-key-dialog.component.html',
  styleUrl: './mcp-key-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class McpKeyDialogComponent {
  private readonly keys = inject(McpKeysService);
  private readonly destroyRef = inject(DestroyRef);

  readonly keyCreated = output();
  readonly closed = output();

  readonly icons = COMMAND_ICONS;
  readonly labelMaxLength = MCP_KEY_LABEL_MAX_LENGTH;
  readonly ownOrders = McpVisibilityValue.OWN_ORDERS;
  readonly allOrders = McpVisibilityValue.ALL_ORDERS;
  readonly limitParams = { max: MCP_KEY_LABEL_MAX_LENGTH, keys: MCP_MAX_ACTIVE_KEYS, days: MCP_KEY_LIFETIME_DAYS };

  readonly label = signal('');
  readonly visibility = signal<McpVisibility>(McpVisibilityValue.OWN_ORDERS);
  readonly busy = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly plainKey = signal<string | null>(null);
  readonly copyState = signal<CopyState>('idle');

  readonly allOrdersChosen = computed(() => this.visibility() === McpVisibilityValue.ALL_ORDERS);
  readonly canCreate = computed(() => {
    const length = this.label().trim().length;
    return !this.busy() && length > 0 && length <= MCP_KEY_LABEL_MAX_LENGTH;
  });

  constructor() {
    this.destroyRef.onDestroy(() => this.plainKey.set(null));
  }

  setLabel(value: string): void {
    this.label.set(value);
    this.errorKey.set(null);
  }

  setVisibility(value: McpVisibility): void {
    this.visibility.set(value);
  }

  submit(event: Event): void {
    event.preventDefault();
    if (!this.canCreate()) return;
    this.busy.set(true);
    this.errorKey.set(null);
    this.keys
      .create({ label: this.label().trim(), visibility: this.visibility() })
      .pipe(
        finalize(() => this.busy.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (answer: McpKeyCreated) => {
          this.plainKey.set(answer.plainKey);
          this.keyCreated.emit();
        },
        error: (error: unknown) => this.errorKey.set(apiErrorKey(error)),
      });
  }

  copyKey(): void {
    this.copyState.set('idle');
    void copyText(this.plainKey()).then((copied) => this.copyState.set(copied ? 'copied' : 'failed'));
  }

  close(): void {
    this.plainKey.set(null);
    this.copyState.set('idle');
    this.closed.emit();
  }
}
