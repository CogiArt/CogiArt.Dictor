// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Where a security notice of the library leads in Dictor: the card "Settings from another app" of the settings page, which
 * disconnects. Dictor connects no apps of its own, so it names no other place.
 */
import { KcOwnerNoticePlaces } from '@cogiart/common/auth';
import { AppPaths } from './app-paths.constants';
import { SETTINGS_APP_LINK_SECTION } from './settings-sections.constants';

export const OWNER_NOTICE_PLACES: KcOwnerNoticePlaces = {
  linkSource: { path: `/${AppPaths.SETTINGS}`, fragment: SETTINGS_APP_LINK_SECTION },
};
