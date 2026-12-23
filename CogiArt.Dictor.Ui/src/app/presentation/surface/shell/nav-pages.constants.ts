// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { KcIconNotesComponent, KcIconTrayComponent } from '@cogiart/common/frame';
import { AppPaths } from '../../../domain/constants/app-paths.constants';
import { NavPage } from './nav-page.interface';

export const NAV_PAGES: readonly NavPage[] = [
  { id: 'drafts', path: `/${AppPaths.DRAFTS}`, labelKey: 'nav.drafts', icon: KcIconNotesComponent, symbol: 'notes' },
  { id: 'filed', path: `/${AppPaths.FILED}`, labelKey: 'nav.filed', icon: KcIconTrayComponent, symbol: 'tray' },
];
