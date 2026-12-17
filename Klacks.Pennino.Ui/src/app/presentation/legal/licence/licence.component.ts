// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Licence page, open without a session: names the licence of Klacks Pennino and the running version, links the source code of that
 * version (AGPL-3.0 section 13) and the full licence text, and lists the licences of the components Pennino uses directly (web
 * interface, server, desktop shell), as their package metadata states them.
 */
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { BUILD_INFO_VALUE } from '../../../../build-info';
import { DEV_BUILD_KEY } from '../../../domain/constants/build-info.constants';
import { LICENCE_FULL_TEXT_URL, LICENCE_NAME, SOURCE_CODE_URL } from '../../../domain/constants/source-code.constants';
import { SERVER_COMPONENTS, SHELL_COMPONENTS, WEB_COMPONENTS } from '../../../domain/constants/third-party-components.constants';
import { toSourceCodeUrl } from '../../../domain/helpers/source-code-url.helper';

@Component({
  selector: 'app-licence',
  imports: [TranslateModule, RouterLink],
  templateUrl: './licence.component.html',
  styleUrl: './licence.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LicenceComponent {
  readonly licence = LICENCE_NAME;
  readonly version = BUILD_INFO_VALUE.version;
  readonly developmentBuild = BUILD_INFO_VALUE.buildKey === DEV_BUILD_KEY;
  readonly sourceCodeUrl = toSourceCodeUrl(SOURCE_CODE_URL, BUILD_INFO_VALUE);
  readonly fullTextUrl = LICENCE_FULL_TEXT_URL;
  readonly sections = [
    { id: 'licence-web', titleKey: 'licence.section-web', components: WEB_COMPONENTS },
    { id: 'licence-server', titleKey: 'licence.section-server', components: SERVER_COMPONENTS },
    { id: 'licence-shell', titleKey: 'licence.section-shell', components: SHELL_COMPONENTS },
  ];
}
