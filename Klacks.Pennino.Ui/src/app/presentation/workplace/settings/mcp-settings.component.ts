// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Card "External AI tools (MCP)" of the settings page: what a connected tool can do (create, read and revise drafts) and never can
 * (release, file, discard, send, change settings, download files or previews), where the texts go (a tool's instruction to the
 * configured AI provider like an own order; what the tool reads to the tool's provider), that without a key the access is off, the
 * list of keys (name, the last four characters, what the key sees, created, last used, expires, state) with a command to revoke an
 * active key after an in-page question, the command that opens the in-page dialog creating a key, and the instructions to connect
 * a tool. The key itself is never in the list; only the dialog that creates it shows it, once.
 * @param keys - The keys of the list, newest first; null before the first answer
 * @param dialogOpen - The dialog creating a key is shown
 * @param confirmRevoke - The key whose revoke is being asked; null when none
 * @param busy - A revoke is being sent
 * @param errorKey - i18n key of the last refusal; null when there is none
 */
import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { finalize } from 'rxjs';
import { McpKeysService } from '../../../application/mcp/mcp-keys.service';
import { apiErrorKey } from '../../../application/shared/api-error.helper';
import { MCP_KEY_LIFETIME_DAYS, McpKeyStateValue } from '../../../domain/constants/mcp.constants';
import { McpKeySummary } from '../../../domain/models/mcp/mcp-key-summary.interface';
import { DATE_TIME_DISPLAY_FORMAT } from '../../shared/formats/date-formats.constants';
import { COMMAND_ICONS } from '../../shared/icon-command/command-icons.constants';
import { IconCommandDirective } from '../../shared/icon-command/icon-command.directive';
import { IconCommandTone } from '../../shared/icon-command/icon-command-tone.type';
import { ToastService } from '../../toast/toast.service';
import { McpConnectInstructionsComponent } from './mcp-connect-instructions.component';
import { McpKeyDialogComponent } from './mcp-key-dialog.component';
import { MCP_KEY_STATE_KEYS, MCP_VISIBILITY_KEYS } from './mcp-labels.constants';

const REVOKED_KEY = 'settings.mcp.revoked';

@Component({
  selector: 'app-mcp-settings',
  imports: [TranslateModule, DatePipe, FaIconComponent, IconCommandDirective, McpKeyDialogComponent, McpConnectInstructionsComponent],
  templateUrl: './mcp-settings.component.html',
  styleUrl: './mcp-settings.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class McpSettingsComponent implements OnInit {
  private readonly mcpKeys = inject(McpKeysService);
  private readonly toast = inject(ToastService);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);

  readonly icons = COMMAND_ICONS;
  readonly dateFormat = DATE_TIME_DISPLAY_FORMAT;
  readonly activeState = McpKeyStateValue.ACTIVE;
  readonly stateKeys = MCP_KEY_STATE_KEYS;
  readonly visibilityKeys = MCP_VISIBILITY_KEYS;
  readonly lifetimeParams = { days: MCP_KEY_LIFETIME_DAYS };

  readonly keys = signal<readonly McpKeySummary[] | null>(null);
  readonly dialogOpen = signal(false);
  readonly confirmRevoke = signal<McpKeySummary | null>(null);
  readonly busy = signal(false);
  readonly errorKey = signal<string | null>(null);

  readonly addTone = computed<IconCommandTone>(() => (this.keys()?.length === 0 ? 'attention' : 'default'));

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.mcpKeys
      .list()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (keys) => this.keys.set(keys),
        error: (error: unknown) => this.errorKey.set(apiErrorKey(error)),
      });
  }

  openDialog(): void {
    this.errorKey.set(null);
    this.confirmRevoke.set(null);
    this.dialogOpen.set(true);
  }

  closeDialog(): void {
    this.dialogOpen.set(false);
  }

  askRevoke(key: McpKeySummary): void {
    this.errorKey.set(null);
    this.confirmRevoke.set(key);
  }

  revoke(): void {
    const key = this.confirmRevoke();
    if (key === null || this.busy()) return;
    this.busy.set(true);
    this.errorKey.set(null);
    this.mcpKeys
      .revoke(key.id)
      .pipe(
        finalize(() => this.busy.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.confirmRevoke.set(null);
          this.toast.showSuccess(this.translate.instant(REVOKED_KEY));
          this.load();
        },
        error: (error: unknown) => {
          this.confirmRevoke.set(null);
          this.errorKey.set(apiErrorKey(error));
          this.load();
        },
      });
  }
}
