// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { KcIconNotesComponent, KcIconTrayComponent } from '@cogiart/common/frame';
import { AppPaths } from '../../../domain/constants/app-paths.constants';
import { NavIconHelpComponent } from '../nav-icons/nav-icon-help.component';
import { NavPage } from './nav-page.interface';

export const NAV_PAGES: readonly NavPage[] = [
  { id: 'drafts', path: `/${AppPaths.DRAFTS}`, labelKey: 'nav.drafts', icon: KcIconNotesComponent },
  { id: 'filed', path: `/${AppPaths.FILED}`, labelKey: 'nav.filed', icon: KcIconTrayComponent },
  { id: 'help', path: `/${AppPaths.HELP}`, labelKey: 'nav.help', icon: NavIconHelpComponent },
];
