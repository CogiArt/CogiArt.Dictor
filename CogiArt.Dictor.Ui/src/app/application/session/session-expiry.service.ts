// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Ends the session in the UI after the API refused a guarded call with 401: marks the session signed out and opens the sign-in page
 * with the page the owner was on (the target of a navigation that is still running, else the current URL). Several calls that fail
 * together navigate once: when the session is already signed out, or the sign-in, setup or return page is open or about to open, nothing
 * navigates. The input bar /bar and the chat panel /panel never navigate (the bar is one line high and shows its own sign-in hint from the session
 * state; the panel only shows the error, the bar leads to the sign-in). Inside a shell with the shared sign-in the source is asked once
 * first (never by the panel or the confirmation, which says itself that nobody is signed in) and a new session keeps the page as it is. After a sign-out that left unsaved input on the page,
 * nothing happens until the owner releases it.
 */
import { inject, Injectable } from '@angular/core';
import { Router } from '@angular/router';
import { KcLinkedSignInService, KcShellSignOutService } from '@cogiart/common/auth';
import { LOGIN_URL, RETURN_URL_PARAMETER } from '../../domain/constants/app-paths.constants';
import { isAuthPageUrl, isConfirmPageUrl, isDockedPageUrl, isPanelPageUrl, safeReturnUrl } from '../../domain/helpers/return-url.helper';
import { SessionState } from '../../domain/models/session/session-state.type';
import { SessionService } from './session.service';

const SIGNED_OUT: SessionState = 'SignedOut';

@Injectable({ providedIn: 'root' })
export class SessionExpiryService {
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);
  private readonly linked = inject(KcLinkedSignInService);
  private readonly signOut = inject(KcShellSignOutService);
  private recovering = false;

  end(): void {
    if (this.recovering || this.signOut.holding()) return;
    const pageUrl = this.currentPageUrl();
    const asksTheSource = !isPanelPageUrl(pageUrl) && !isConfirmPageUrl(pageUrl);
    if (this.session.state() !== SIGNED_OUT && this.linked.takesPart() && asksTheSource) {
      this.recovering = true;
      void this.linked.afterUnauthorized().then((signedIn) => {
        this.recovering = false;
        if (signedIn) this.session.refresh().subscribe();
        else this.showSignedOut();
      });
      return;
    }
    this.showSignedOut();
  }

  openSignIn(): void {
    this.session.markSignedOut();
    const pageUrl = this.currentPageUrl();
    if (!isAuthPageUrl(pageUrl) && !isDockedPageUrl(pageUrl)) void this.router.navigate([LOGIN_URL]);
  }

  private showSignedOut(): void {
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
