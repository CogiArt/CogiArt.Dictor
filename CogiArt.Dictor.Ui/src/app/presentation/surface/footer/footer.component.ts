// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Footer of the signed-in pages with the links to the imprint page, the privacy page and the source code of the running version
 * (AGPL-3.0). Not shown in the compact answer window (/w) and the input bar (/bar), which live outside the shell.
 */
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TranslateModule } from '@ngx-translate/core';
import { LegalLinksComponent } from '../../legal/legal-links/legal-links.component';

@Component({
  selector: 'app-footer',
  imports: [TranslateModule, LegalLinksComponent],
  templateUrl: './footer.component.html',
  styleUrl: './footer.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FooterComponent {}
