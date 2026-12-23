// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Gives the sign-out of CogiArt.Common Dictor's session, once per window: the call that ends it at the server and the step that
 * shows Dictor as signed out. Every window but the chat panel does this, so that a sign-out in any app of the client reaches it.
 * @param start - Registers the host
 */
import { inject, Injectable } from '@angular/core';
import { KcShellSignOutService } from '@cogiart/common/auth';
import { DataSessionService } from '../../infrastructure/api/data-session.service';
import { SessionExpiryService } from './session-expiry.service';

@Injectable({ providedIn: 'root' })
export class ShellSignOutHostService {
  private readonly signOut = inject(KcShellSignOutService);
  private readonly api = inject(DataSessionService);
  private readonly expiry = inject(SessionExpiryService);

  start(): void {
    this.signOut.start({ endSession: () => this.api.logout(), showSignedOut: () => this.expiry.openSignIn() });
  }
}
