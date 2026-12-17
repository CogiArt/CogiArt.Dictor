// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Top bar with the Pennino name (a link to the start page, a new order) and the sign-out of this browser. Only a confirmed
 * sign-out (204) opens the sign-in page; a failed one says that the owner may still be signed in.
 */
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faRightFromBracket } from '@fortawesome/free-solid-svg-icons';
import { NgbTooltip } from '@ng-bootstrap/ng-bootstrap';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { finalize } from 'rxjs';
import { SessionService } from '../../../application/session/session.service';
import { DEFAULT_SIGNED_IN_URL, LOGIN_URL } from '../../../domain/constants/app-paths.constants';
import { ToastService } from '../../toast/toast.service';

const SIGN_OUT_ERROR_KEY = 'header.sign-out-failed';

@Component({
  selector: 'app-header',
  imports: [TranslateModule, NgbTooltip, RouterLink, FaIconComponent],
  templateUrl: './header.component.html',
  styleUrl: './header.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HeaderComponent {
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly translate = inject(TranslateService);

  protected readonly homeUrl = DEFAULT_SIGNED_IN_URL;
  protected readonly signOutIcon = faRightFromBracket;
  readonly signingOut = signal(false);

  signOut(): void {
    if (this.signingOut()) return;
    this.signingOut.set(true);
    this.session
      .logout()
      .pipe(finalize(() => this.signingOut.set(false)))
      .subscribe({
        next: () => void this.router.navigateByUrl(LOGIN_URL),
        error: () => this.toast.showError(this.translate.instant(SIGN_OUT_ERROR_KEY)),
      });
  }
}
