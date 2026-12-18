// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Ends the session in the UI after the API refused a guarded call with 401: marks the session signed out and opens the sign-in page
 * with the page the owner was on (the target of a navigation that is still running, else the current URL). Several calls that fail
 * together navigate once: when the session is already signed out, or the sign-in or setup page is open or about to open, nothing
 * navigates. The input bar /bar and the chat panel /panel never navigate (the bar is one line high and shows its own sign-in hint from the session
 * state; the panel only shows the error, the bar leads to the sign-in).
 */
import { inject, Injectable } from '@angular/core';
import { Router } from '@angular/router';
import { LOGIN_URL, RETURN_URL_PARAMETER } from '../../domain/constants/app-paths.constants';
import { isAuthPageUrl, isDockedPageUrl, safeReturnUrl } from '../../domain/helpers/return-url.helper';
import { SessionState } from '../../domain/models/session/session-state.type';
import { SessionService } from './session.service';

const SIGNED_OUT: SessionState = 'SignedOut';

@Injectable({ providedIn: 'root' })
export class SessionExpiryService {
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);

  end(): void {
    const alreadySignedOut = this.session.state() === SIGNED_OUT;
    this.session.markSignedOut();
    const pageUrl = this.currentPageUrl();
    if (!alreadySignedOut && !isAuthPageUrl(pageUrl) && !isDockedPageUrl(pageUrl)) {
      void this.router.navigate([LOGIN_URL], { queryParams: { [RETURN_URL_PARAMETER]: safeReturnUrl(pageUrl) } });
    }
  }

  private currentPageUrl(): string {
    const navigation = this.router.currentNavigation();
    return navigation ? this.router.serializeUrl(navigation.finalUrl ?? navigation.extractedUrl) : this.router.url;
  }
}
