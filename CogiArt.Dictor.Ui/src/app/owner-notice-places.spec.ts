// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/** A security notice leads to the card of the settings that disconnects: the app tells the library where that is. */
import { KC_OWNER_NOTICE_PLACES } from '@cogiart/common/auth';
import { appConfig } from './app.config';
import { OWNER_NOTICE_PLACES } from './domain/constants/owner-notice-places.constants';

describe('owner notice places', () => {
  it('are given to the library', () => {
    expect(appConfig.providers).toContainEqual({ provide: KC_OWNER_NOTICE_PLACES, useValue: OWNER_NOTICE_PLACES });
  });

  it('lead to the card of the connection on the settings page', () => {
    expect(OWNER_NOTICE_PLACES.linkSource).toEqual({ path: '/settings', fragment: 'settings-app-link' });
  });
});
