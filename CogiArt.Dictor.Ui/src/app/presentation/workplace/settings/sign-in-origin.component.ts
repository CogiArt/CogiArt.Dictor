// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The line of "Anmeldung und Sicherheit" that says how this session was opened: through the app that signs in for Dictor, or with
 * Dictor's own password. Nothing in a plain browser with its own password, where there is only one way.
 */
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { TranslateModule } from '@ngx-translate/core';
import { KcLinkedSignInService } from '@cogiart/common/auth';
import { SourceNameService } from '../../../application/linked/source-name.service';
import { SessionService } from '../../../application/session/session.service';

@Component({
  selector: 'app-sign-in-origin',
  imports: [TranslateModule],
  template: `@if (line(); as shown) {
    <p class="page-note" id="settings-sign-in-origin">{{ shown.key | translate: { name: shown.name } }}</p>
  }`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SignInOriginComponent {
  private readonly session = inject(SessionService);
  private readonly linked = inject(KcLinkedSignInService);
  private readonly sourceName = inject(SourceNameService);

  readonly line = computed(() => {
    const name = this.sourceName.name() || this.linked.sourceName();
    if (this.session.throughSource()) {
      return { key: name === null ? 'settings.security.signed-in-source-generic' : 'settings.security.signed-in-source', name };
    }
    return this.linked.takesPart() ? { key: 'settings.security.signed-in-password', name } : null;
  });
}
