// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { faBoxArchive, faCircleQuestion, faFileLines, faGear, faPenNib } from '@fortawesome/free-solid-svg-icons';
import { AppPaths } from '../../../domain/constants/app-paths.constants';
import { NavItem } from './nav-item.interface';

export const NAV_ITEMS: readonly NavItem[] = [
  { id: 'new', path: AppPaths.NEW_ORDER, labelKey: 'nav.new-order', icon: faPenNib },
  { id: 'drafts', path: AppPaths.DRAFTS, labelKey: 'nav.drafts', icon: faFileLines },
  { id: 'filed', path: AppPaths.FILED, labelKey: 'nav.filed', icon: faBoxArchive },
];

export const NAV_BOTTOM_ITEMS: readonly NavItem[] = [
  { id: 'help', path: AppPaths.HELP, labelKey: 'nav.help', icon: faCircleQuestion },
  { id: 'settings', path: AppPaths.SETTINGS, labelKey: 'nav.settings', icon: faGear },
];
