// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { kcUnsavedInputGuard } from '@cogiart/common/frame';
import { KC_CONFIRM_PAGE_PATH, KcConfirmPageComponent } from '@cogiart/common/confirm';
import { KcHouseReturnComponent } from '@cogiart/common/house-return';
import { signedInGuard } from './application/session/signed-in.guard';
import { routes } from './app.routes';
import { AppPaths, ORDER_ID_PARAMETER } from './domain/constants/app-paths.constants';
import { KC_CONFIRM_SIGN_IN_PAGE } from '@cogiart/common/confirm';
import { appConfig } from './app.config';
import { LOGIN_URL } from './domain/constants/app-paths.constants';

describe('routes', () => {
  const inShell = routes.find((route) => route.path === '' && route.children !== undefined)?.children ?? [];

  // The shell brings the library's frame and bar with it: the sign-in pages do not pay for that at the start.
  it('loads the workplace shell only when a workplace page is opened', () => {
    const shell = routes.find((route) => route.path === '' && route.children !== undefined);

    expect(shell?.component).toBeUndefined();
    expect(shell?.loadComponent).toBeDefined();
  });

  it('answers /from-house first, at once and without a guard', () => {
    expect(routes[0]).toEqual({ path: 'from-house', component: KcHouseReturnComponent });
  });

  it('shows the confirmation at the address of CogiArt.Common, at once, outside the shell and without a guard', () => {
    expect(routes.find((route) => route.path === KC_CONFIRM_PAGE_PATH)).toEqual({ path: 'modal/confirm', component: KcConfirmPageComponent });
  });

  it('opens the overview at the start, behind the sign-in like every page of the shell', () => {
    const shell = routes.find((route) => route.path === '' && route.children !== undefined);

    expect(shell?.canActivate).toEqual([signedInGuard]);
    expect(inShell.find((route) => route.path === '')?.redirectTo).toBe('/overview');
    expect(inShell.find((route) => route.path === AppPaths.OVERVIEW)?.loadComponent).toBeDefined();
    expect(routes.filter((route) => route.path === AppPaths.OVERVIEW)).toEqual([]);
  });

  it.each([AppPaths.BAR, AppPaths.PANEL])('keeps /%s for the desktop client', (path) => {
    expect(routes.find((route) => route.path === path)?.loadComponent).toBeDefined();
  });

  it.each([AppPaths.DRAFTS, AppPaths.FILED, AppPaths.WINDOW])('keeps the address /%s', (path) => {
    expect(inShell.find((route) => route.path === path)?.loadComponent).toBeDefined();
  });

  it.each([AppPaths.SETTINGS, AppPaths.PROFILE, `${AppPaths.ORDERS}/:${ORDER_ID_PARAMETER}`])('asks before unsaved input on /%s is thrown away', (path) => {
    expect(inShell.find((route) => route.path === path)?.canDeactivate).toEqual([kcUnsavedInputGuard]);
  });

  it('names the sign-in page to the confirmation page', () => {
    expect(appConfig.providers).toContainEqual({ provide: KC_CONFIRM_SIGN_IN_PAGE, useValue: LOGIN_URL });
  });
});
