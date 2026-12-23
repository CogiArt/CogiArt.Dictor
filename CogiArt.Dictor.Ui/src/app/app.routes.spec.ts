// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { kcUnsavedInputGuard } from '@cogiart/common/frame';
import { routes } from './app.routes';
import { AppPaths } from './domain/constants/app-paths.constants';

describe('routes', () => {
  const inShell = routes.find((route) => route.path === '' && route.children !== undefined)?.children ?? [];

  it.each([AppPaths.SETTINGS, AppPaths.PROFILE])('asks before unsaved input on /%s is thrown away', (path) => {
    expect(inShell.find((route) => route.path === path)?.canDeactivate).toEqual([kcUnsavedInputGuard]);
  });
});
