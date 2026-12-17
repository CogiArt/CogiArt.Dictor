// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Sign-in page: one password field (Pennino has one owner). On success it opens the requested page; a refusal is shown by its
 * status code only (401 wrong password, 409 no owner yet, 429 the sign-in brake locks: the page names the seconds from Retry-After).
 * Below the form: the legal links. The field is emptied when the request is sent, whatever the answer.
 * When the API did not answer the state request, the page says so and offers to ask again.
 * @param returnUrl - Query parameter: the page to open after sign-in (accepted only inside the app)
 */
import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { finalize } from 'rxjs';
import { SessionService } from '../../../application/session/session.service';
import { apiErrorKey, retryAfterSeconds } from '../../../application/shared/api-error.helper';
import { SETUP_URL } from '../../../domain/constants/app-paths.constants';
import {
  LOGIN_BRAKED_ERROR_KEY,
  SETUP_FIRST_ERROR_KEY,
  WRONG_PASSWORD_ERROR_KEY,
} from '../../../domain/constants/error-keys.constants';
import { HttpStatus } from '../../../domain/constants/http-status.constants';
import { safeReturnUrl } from '../../../domain/helpers/return-url.helper';
import { LegalLinksComponent } from '../../legal/legal-links/legal-links.component';

const EMPTY_PASSWORD_KEY = 'login.empty';


@Component({
  selector: 'app-login',
  imports: [TranslateModule, FormsModule, LegalLinksComponent],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoginComponent {
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);

  readonly returnUrl = input<string | undefined>(undefined);
  readonly password = signal('');
  readonly busy = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly retryAfterSeconds = signal(0);
  readonly unreachable = this.session.checkFailed;
  readonly maxLength = this.session.passwordMaxLength;

  submit(event: Event): void {
    event.preventDefault();
    if (this.busy()) return;
    const password = this.password();
    if (password === '') {
      this.errorKey.set(EMPTY_PASSWORD_KEY);
      return;
    }
    this.password.set('');
    this.busy.set(true);
    this.errorKey.set(null);
    this.session
      .login(password)
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: () => void this.router.navigateByUrl(safeReturnUrl(this.returnUrl())),
        error: (error: unknown) => this.refused(error),
      });
  }

  retryConnection(): void {
    this.session.refresh().subscribe((state) => {
      if (state === 'SetupRequired') void this.router.navigateByUrl(SETUP_URL);
    });
  }

  private refused(error: unknown): void {
    const status = (error as { status?: number }).status;
    if (status === HttpStatus.UNAUTHORIZED) {
      this.errorKey.set(WRONG_PASSWORD_ERROR_KEY);
    } else if (status === HttpStatus.TOO_MANY_REQUESTS) {
      this.retryAfterSeconds.set(retryAfterSeconds(error));
      this.errorKey.set(LOGIN_BRAKED_ERROR_KEY);
    } else if (status === HttpStatus.CONFLICT) {
      this.errorKey.set(SETUP_FIRST_ERROR_KEY);
    } else {
      this.errorKey.set(apiErrorKey(error));
    }
  }
}
