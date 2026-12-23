// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Profile page of Dictor (who I am): theme and language (the appearance card of CogiArt.Common, stored on the server), the sender
 * details Dictor writes into documents, and the section sign-in and security (password, authenticator, sign-in log).
 */
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TranslateModule } from '@ngx-translate/core';
import { AppearanceCardComponent } from '@cogiart/common/appearance/card';
import { KcAppSectionsComponent, KcPageTitleComponent } from '@cogiart/common/frame';
import { ProfileSettingsComponent } from '../settings/profile-settings.component';
import { SecuritySettingsComponent } from '../settings/security-settings.component';

@Component({
  selector: 'app-profile',
  imports: [TranslateModule, AppearanceCardComponent, KcAppSectionsComponent, KcPageTitleComponent, ProfileSettingsComponent, SecuritySettingsComponent],
  templateUrl: './profile.component.html',
  styleUrl: './profile.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProfileComponent {}
