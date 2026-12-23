// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { AppPaths } from '../../../domain/constants/app-paths.constants';
import { NavIconDraftsComponent } from '../nav-icons/nav-icon-drafts.component';
import { NavIconFiledComponent } from '../nav-icons/nav-icon-filed.component';
import { NavIconHelpComponent } from '../nav-icons/nav-icon-help.component';
import { NavIconNewComponent } from '../nav-icons/nav-icon-new.component';
import { NavPage } from './nav-page.interface';

export const NAV_PAGES: readonly NavPage[] = [
  { id: 'new', path: `/${AppPaths.WINDOW}`, labelKey: 'nav.new-order', icon: NavIconNewComponent },
  { id: 'drafts', path: `/${AppPaths.DRAFTS}`, labelKey: 'nav.drafts', icon: NavIconDraftsComponent },
  { id: 'filed', path: `/${AppPaths.FILED}`, labelKey: 'nav.filed', icon: NavIconFiledComponent },
  { id: 'help', path: `/${AppPaths.HELP}`, labelKey: 'nav.help', icon: NavIconHelpComponent },
];
