// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { kcUnsavedInputGuard } from '@cogiart/common/frame';
import { KcHouseReturnComponent } from '@cogiart/common/house-return';
import { routes } from './app.routes';
import { AppPaths } from './domain/constants/app-paths.constants';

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

  it.each([AppPaths.SETTINGS, AppPaths.PROFILE])('asks before unsaved input on /%s is thrown away', (path) => {
    expect(inShell.find((route) => route.path === path)?.canDeactivate).toEqual([kcUnsavedInputGuard]);
  });
});
