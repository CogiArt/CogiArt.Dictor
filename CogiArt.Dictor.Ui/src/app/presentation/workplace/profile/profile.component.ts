// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Profile page of Dictor (who I am): theme and language (the appearance card of CogiArt.Common, stored on the server), the sender
 * details Dictor writes into documents, the way to the help (which has no place in the rail), both in the shared card grid, and the section sign-in and security (password, authenticator, sign-in log).
 */
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { KcLinkedProfileCardComponent } from '@cogiart/common/app-link';
import { RouterLink } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { AppearanceCardComponent } from '@cogiart/common/appearance/card';
import { KcAppSectionsComponent, KcPageTitleComponent, KcSettingsCardComponent } from '@cogiart/common/frame';
import { HELP_URL } from '../../../domain/constants/app-paths.constants';
import { PROFILE_SECURITY_SECTION, PROFILE_SENDER_SECTION } from '../../../domain/constants/settings-sections.constants';
import { scrollToSection } from '../../shared/fragment-scroll/scroll-to-section';
import { ProfileSettingsComponent } from '../settings/profile-settings.component';
import { SecuritySettingsComponent } from '../settings/security-settings.component';

@Component({
  selector: 'app-profile',
  imports: [
    KcLinkedProfileCardComponent,
    TranslateModule,
    RouterLink,
    AppearanceCardComponent,
    KcAppSectionsComponent,
    KcPageTitleComponent,
    KcSettingsCardComponent,
    ProfileSettingsComponent,
    SecuritySettingsComponent,
  ],
  templateUrl: './profile.component.html',
  styleUrl: './profile.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProfileComponent {
  readonly helpUrl = HELP_URL;

  constructor() {
    scrollToSection([PROFILE_SENDER_SECTION, PROFILE_SECURITY_SECTION]);
  }
}
