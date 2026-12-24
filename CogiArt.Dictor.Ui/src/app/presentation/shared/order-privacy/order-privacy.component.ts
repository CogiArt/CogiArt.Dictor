// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The lines under an order input that say where the typed text, the text of attachments and dictated recordings go (the model of
 * the task "writing", "on your PC" (on a server install: "on the server") only for a loopback address, or nowhere without a model), with a link to the providers while none
 * is set up.
 * @param settings - The writing model; null while it is not loaded, then only the line about recordings shows
 */
import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { SessionService } from '../../../application/session/session.service';
import { SETTINGS_URL } from '../../../domain/constants/app-paths.constants';
import { SETTINGS_APP_LINK_SECTION } from '../../../domain/constants/settings-sections.constants';
import { WritingModel } from '../../../domain/models/settings/writing-model.interface';

@Component({
  selector: 'app-order-privacy',
  imports: [TranslateModule, RouterLink],
  templateUrl: './order-privacy.component.html',
  styleUrl: './order-privacy.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OrderPrivacyComponent {
  readonly settings = input.required<WritingModel | null>();
  private readonly session = inject(SessionService);
  private readonly serverMode = this.session.serverMode;
  readonly signInAtHouse = this.session.signInAtHouse;

  readonly settingsUrl = SETTINGS_URL;
  readonly appLinkSectionId = SETTINGS_APP_LINK_SECTION;
  readonly privacy = computed(() => {
    const settings = this.settings();
    if (settings === null) return null;
    if (!settings.configured) return { key: 'window.privacy-none', model: '' };
    const model = settings.modelName ?? '';
    if (!settings.local) return { key: 'window.privacy-model', model };
    return { key: this.serverMode() ? 'window.privacy-local-server' : 'window.privacy-local', model };
  });
}
