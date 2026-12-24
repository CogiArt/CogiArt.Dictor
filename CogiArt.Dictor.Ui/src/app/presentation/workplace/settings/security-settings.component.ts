// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Section "Anmeldung und Sicherheit" of the profile page: Dictor's password change, the authenticator card of CogiArt.Common (set up with
 * QR code and the key to type in, confirm with a code, recovery codes shown once, new recovery codes, remove; each with its own
 * step-up when the API asks) and the sign-in log of CogiArt.Common. In the local mode the authenticator stays optional: the sign-in
 * asks for a code only after the owner set one up here. There is no list of open sessions (the library has none); a password change
 * signs out every other session. Where the owner signs in at the house, password and authenticator are kept there and only the log is left.
 */
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { TranslateModule } from '@ngx-translate/core';
import { KcSignInLogCardComponent, KcTotpCardComponent } from '@cogiart/common/auth';
import { KcSectionHeaderComponent } from '@cogiart/common/frame';
import { SessionService } from '../../../application/session/session.service';
import { PasswordChangeComponent } from './password-change.component';
import { SignInOriginComponent } from './sign-in-origin.component';

@Component({
  selector: 'app-security-settings',
  imports: [TranslateModule, KcSectionHeaderComponent, PasswordChangeComponent, SignInOriginComponent, KcTotpCardComponent, KcSignInLogCardComponent],
  templateUrl: './security-settings.component.html',
  styleUrl: './security-settings.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SecuritySettingsComponent {
  private readonly session = inject(SessionService);

  readonly atHouse = this.session.signInAtHouse;
  readonly intro = computed(() => {
    if (this.atHouse()) return 'settings.security.intro-house';
    return this.session.serverMode() ? 'settings.security.intro-server' : 'settings.security.intro';
  });
}
