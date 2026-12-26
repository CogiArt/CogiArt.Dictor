// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The access for external AI tools as it shows inside a frame around several apps: the name and state of every access, read only and
 * without any part of a token: Dictor takes only these three fields of the list, and nothing of the library that could make or take
 * an access. An access is given and taken away on Dictor's own page, so every command leads there. When the list
 * cannot be read, the card holds only the sentence that says where it is managed.
 * @param tokens - The accesses; null before they are read and when reading failed
 */
import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { toSignal } from '@angular/core/rxjs-interop';
import { KC_API_BASE, KcIconCommandDirective, safeWebAddress } from '@cogiart/common/core';
import { KC_FRAME_OUTSIDE, KcOwnPageNoteComponent, KcSettingsCardComponent } from '@cogiart/common/frame';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faPlus, faTrash } from '@fortawesome/free-solid-svg-icons';
import { TranslateModule } from '@ngx-translate/core';
import { catchError, of } from 'rxjs';
import { ListedAccess } from './listed-access.interface';

const LIST_PATH = '/mcp/tokens';
const STATE_KEYS: Readonly<Record<string, string>> = {
  Active: 'mcp-settings.state.active',
  Expired: 'mcp-settings.state.expired',
  Revoked: 'mcp-settings.state.revoked',
};

@Component({
  selector: 'app-framed-mcp-card',
  imports: [FaIconComponent, KcIconCommandDirective, KcOwnPageNoteComponent, KcSettingsCardComponent, TranslateModule],
  templateUrl: './framed-mcp-card.component.html',
  styleUrl: './framed-mcp-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FramedMcpCardComponent {
  protected readonly icons = { create: faPlus, revoke: faTrash };
  protected readonly tokens = toSignal<readonly ListedAccess[] | null>(
    inject(HttpClient)
      .get<readonly ListedAccess[]>(inject(KC_API_BASE) + LIST_PATH)
      .pipe(catchError(() => of(null))),
    { initialValue: null },
  );
  private readonly window = inject(DOCUMENT).defaultView;
  private readonly origin = safeWebAddress(inject(KC_FRAME_OUTSIDE, { optional: true })?.ownAddress ?? null);
  /** Without a known address of the app there is nowhere to lead, so no command is shown. */
  protected readonly leads = this.origin !== null;

  protected stateKey(token: ListedAccess): string {
    return STATE_KEYS[token.state] ?? STATE_KEYS['Expired'];
  }

  protected openOwnPage(): void {
    if (this.origin !== null) this.window?.open(this.origin + '/settings', '_blank', 'noopener,noreferrer');
  }
}
