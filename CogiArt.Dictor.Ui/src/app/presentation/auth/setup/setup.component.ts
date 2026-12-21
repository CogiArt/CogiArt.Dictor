// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * First-start page, shown only while no owner exists: the owner chooses the password (at least 12 characters) and types it a
 * second time. The setup signs the owner in at once and opens the start page; a 409 means another tab finished the setup first,
 * so the page opens the sign-in. Both fields are emptied when the request is sent. Below the form: the legal links.
 */
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { finalize } from 'rxjs';
import { SessionService } from '../../../application/session/session.service';
import { apiErrorKey } from '../../../application/shared/api-error.helper';
import { DEFAULT_SIGNED_IN_URL, LOGIN_URL } from '../../../domain/constants/app-paths.constants';
import { HttpStatus } from '../../../domain/constants/http-status.constants';
import { LegalLinksComponent } from '../../legal/legal-links/legal-links.component';

const TOO_SHORT_KEY = 'setup.too-short';
const MISMATCH_KEY = 'setup.mismatch';

@Component({
  selector: 'app-setup',
  imports: [TranslateModule, FormsModule, LegalLinksComponent],
  templateUrl: './setup.component.html',
  styleUrl: './setup.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SetupComponent {
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);

  readonly password = signal('');
  readonly confirmation = signal('');
  readonly busy = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly minLength = this.session.passwordMinLength;
  readonly maxLength = this.session.passwordMaxLength;

  submit(event: Event): void {
    event.preventDefault();
    if (this.busy()) return;
    const password = this.password();
    if (password.length < this.minLength()) {
      this.errorKey.set(TOO_SHORT_KEY);
      return;
    }
    if (password !== this.confirmation()) {
      this.errorKey.set(MISMATCH_KEY);
      return;
    }
    this.password.set('');
    this.confirmation.set('');
    this.busy.set(true);
    this.errorKey.set(null);
    this.session
      .setup(password)
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: () => void this.router.navigateByUrl(DEFAULT_SIGNED_IN_URL),
        error: (error: unknown) => {
          if ((error as { status?: number }).status === HttpStatus.CONFLICT) {
            void this.router.navigateByUrl(LOGIN_URL);
            return;
          }
          this.errorKey.set(apiErrorKey(error));
        },
      });
  }
}
