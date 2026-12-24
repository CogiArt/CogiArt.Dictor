// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Sign-in page: one password field (Dictor has one owner) and, when the owner has set up an authenticator, one code field that takes the
 * authenticator code or a recovery code. On success it opens the requested page; a refusal is shown by its status code only (400 the code
 * is missing, 401 wrong password or code, 409 no owner yet, 429 the sign-in brake locks: the page names the minutes from Retry-After).
 * Below the form: the legal links. Both fields are emptied when the request is sent, whatever the answer.
 * When the API did not answer the state request, the page says so and offers to ask again. Inside a shell with the shared sign-in
 * the source is asked first (kc-linked-sign-in of CogiArt.Common) and the form is the emergency password; the window also takes the
 * jumps of the shell there, so that a waiting request is answered after the sign-in. A sign-out from the shell aborts a running
 * password sign-in. When the source can not be used (not connected, no right, refused) the page says so.
 * Where the owner signs in at the house there is no form: in a plain browser the button that leads there, inside a shell the text that
 * says so, or that the client has to be updated.
 * @param returnUrl - Query parameter: the page to open after sign-in (accepted only inside the app)
 */
import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { finalize, Subject, takeUntil } from 'rxjs';
import { KcLinkedSignInComponent, KcLinkedSignInService, KcSignInPhase } from '@cogiart/common/auth';
import { KcShellBridgeService, KcShellHostService, KcShellMessageType } from '@cogiart/common/core';
import { KcHouseSignInComponent } from '@cogiart/common/house-return';
import { SessionService } from '../../../application/session/session.service';
import { apiErrorKey, retryAfterSeconds } from '../../../application/shared/api-error.helper';
import { SETUP_URL } from '../../../domain/constants/app-paths.constants';
import { SECOND_FACTOR_MAX_LENGTH } from '../../../domain/constants/password-rules.constants';
import {
  CODE_MISSING_ERROR_KEY,
  LOGIN_BRAKED_ERROR_KEY,
  SETUP_FIRST_ERROR_KEY,
  WRONG_PASSWORD_ERROR_KEY,
  WRONG_PASSWORD_OR_CODE_ERROR_KEY,
} from '../../../domain/constants/error-keys.constants';
import { HttpStatus } from '../../../domain/constants/http-status.constants';
import { safeReturnUrl } from '../../../domain/helpers/return-url.helper';
import { LegalLinksComponent } from '../../legal/legal-links/legal-links.component';

const EMPTY_PASSWORD_KEY = 'login.empty';
const SECONDS_PER_MINUTE = 60;


@Component({
  selector: 'app-login',
  imports: [TranslateModule, FormsModule, NgTemplateOutlet, KcLinkedSignInComponent, KcHouseSignInComponent, LegalLinksComponent],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoginComponent {
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);
  private readonly linked = inject(KcLinkedSignInService);

  readonly returnUrl = input<string | undefined>(undefined);
  readonly password = signal('');
  readonly secondFactor = signal('');
  readonly busy = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly retryAfterMinutes = signal(0);
  readonly unreachable = this.session.checkFailed;
  readonly maxLength = this.session.passwordMaxLength;
  readonly secondFactorRequired = this.session.secondFactorRequired;
  readonly secondFactorMaxLength = SECOND_FACTOR_MAX_LENGTH;

  private readonly signedOutByShell = new Subject<void>();

  readonly atHouse = this.session.signInAtHouse;
  readonly hosted = inject(KcShellHostService).isHosted();
  readonly passesSignIn = inject(KcShellBridgeService).passesSignIn();

  readonly sharedSignIn = computed(() => this.linked.takesPart() && this.session.state() === 'SignedOut');

  readonly sourceName = this.linked.sourceName;
  readonly sourceNotUsable = computed(() =>
    this.sharedSignIn() && this.linked.phase() === KcSignInPhase.OWN_SIGN_IN && typeof this.linked.connection() === 'string',
  );

  constructor() {
    const forget = inject(KcShellBridgeService).onMessage((message) => {
      if (message.type === KcShellMessageType.SIGNED_OUT) this.signedOutByShell.next();
    });
    inject(DestroyRef).onDestroy(forget);
  }

  onLinkedSignedIn(): void {
    this.session.refresh().subscribe((state) => {
      if (state === 'SignedIn') void this.router.navigateByUrl(safeReturnUrl(this.returnUrl()));
    });
  }

  submit(event: Event): void {
    event.preventDefault();
    if (this.busy()) return;
    const password = this.password();
    if (password === '') {
      this.errorKey.set(EMPTY_PASSWORD_KEY);
      return;
    }
    const secondFactor = this.secondFactor();
    this.password.set('');
    this.secondFactor.set('');
    this.busy.set(true);
    this.errorKey.set(null);
    this.session
      .login(password, this.secondFactorRequired() ? secondFactor : undefined)
      .pipe(takeUntil(this.signedOutByShell), finalize(() => this.busy.set(false)))
      .subscribe({
        next: () => {
          if (this.linked.takesPart()) this.linked.signedIn();
          void this.router.navigateByUrl(safeReturnUrl(this.returnUrl()));
        },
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
      this.errorKey.set(this.secondFactorRequired() ? WRONG_PASSWORD_OR_CODE_ERROR_KEY : WRONG_PASSWORD_ERROR_KEY);
    } else if (status === HttpStatus.BAD_REQUEST && this.secondFactorRequired()) {
      this.errorKey.set(CODE_MISSING_ERROR_KEY);
    } else if (status === HttpStatus.TOO_MANY_REQUESTS) {
      this.retryAfterMinutes.set(Math.max(1, Math.ceil(retryAfterSeconds(error) / SECONDS_PER_MINUTE)));
      this.errorKey.set(LOGIN_BRAKED_ERROR_KEY);
    } else if (status === HttpStatus.CONFLICT) {
      this.errorKey.set(SETUP_FIRST_ERROR_KEY);
    } else {
      this.errorKey.set(apiErrorKey(error));
    }
  }
}
