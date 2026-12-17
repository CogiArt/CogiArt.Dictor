// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The three legal links of Pennino, Impressum | Datenschutz | Quellcode (AGPL-3.0), shared by the footer and the sign-in and setup
 * pages. The imprint and privacy links stay inside the app; the source code link opens the repository (a release build: the tag of
 * the running version) in a new tab without the opener.
 * @param idPrefix - Prefix of the link ids (footer, login, setup), so each place has stable ids such as footer-imprint-link
 */
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { BUILD_INFO_VALUE } from '../../../../build-info';
import { AppPaths } from '../../../domain/constants/app-paths.constants';
import { SOURCE_CODE_URL } from '../../../domain/constants/source-code.constants';
import { toSourceCodeUrl } from '../../../domain/helpers/source-code-url.helper';

@Component({
  selector: 'app-legal-links',
  imports: [TranslateModule, RouterLink],
  templateUrl: './legal-links.component.html',
  styleUrl: './legal-links.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LegalLinksComponent {
  readonly idPrefix = input.required<string>();

  readonly imprintPath = `/${AppPaths.IMPRINT}`;
  readonly privacyPath = `/${AppPaths.PRIVACY}`;
  readonly sourceCodeUrl = toSourceCodeUrl(SOURCE_CODE_URL, BUILD_INFO_VALUE);
}
