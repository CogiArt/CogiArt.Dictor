// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { Routes } from '@angular/router';
import { kcUnsavedInputGuard } from '@cogiart/common/frame';
import { KcConfirmPageComponent } from '@cogiart/common/confirm';
import { KcHouseReturnComponent } from '@cogiart/common/house-return';
import { setupRequiredGuard } from './application/session/setup-required.guard';
import { signedInGuard } from './application/session/signed-in.guard';
import { signedOutGuard } from './application/session/signed-out.guard';
import { AppPaths, ORDER_ID_PARAMETER } from './domain/constants/app-paths.constants';

export const routes: Routes = [
  // First, without a guard and part of the start file: the answer of the house in its fragment has to reach this page as it came.
  { path: AppPaths.FROM_HOUSE, component: KcHouseReturnComponent },
  // Without a guard: signed out, the confirmation says so itself.
  { path: AppPaths.CONFIRM, component: KcConfirmPageComponent },
  {
    path: AppPaths.SETUP,
    canActivate: [setupRequiredGuard],
    loadComponent: () => import('./presentation/auth/setup/setup.component').then((m) => m.SetupComponent),
  },
  {
    path: AppPaths.LOGIN,
    canActivate: [signedOutGuard],
    loadComponent: () => import('./presentation/auth/login/login.component').then((m) => m.LoginComponent),
  },
  {
    path: AppPaths.BAR,
    loadComponent: () => import('./presentation/bar/bar.component').then((m) => m.BarComponent),
  },
  {
    path: AppPaths.PANEL,
    loadComponent: () => import('./presentation/panel/panel.component').then((m) => m.PanelComponent),
  },
  {
    path: AppPaths.IMPRINT,
    loadComponent: () => import('./presentation/legal/imprint/imprint.component').then((m) => m.ImprintComponent),
  },
  {
    path: AppPaths.PRIVACY,
    loadComponent: () => import('./presentation/legal/privacy/privacy.component').then((m) => m.PrivacyComponent),
  },
  {
    path: AppPaths.LICENCE,
    loadComponent: () => import('./presentation/legal/licence/licence.component').then((m) => m.LicenceComponent),
  },
  {
    path: '',
    // Loaded on demand: the shell carries the library's frame and bar, which the sign-in pages and the bar window do without.
    loadComponent: () => import('./presentation/surface/shell/shell.component').then((m) => m.ShellComponent),
    canActivate: [signedInGuard],
    runGuardsAndResolvers: 'always',
    children: [
      { path: '', pathMatch: 'full', redirectTo: `/${AppPaths.OVERVIEW}` },
      {
        path: AppPaths.OVERVIEW,
        loadComponent: () => import('./presentation/workplace/overview/overview.component').then((m) => m.OverviewComponent),
      },
      {
        path: AppPaths.WINDOW,
        loadComponent: () => import('./presentation/window/window.component').then((m) => m.WindowComponent),
      },
      {
        path: AppPaths.DRAFTS,
        loadComponent: () => import('./presentation/workplace/drafts/drafts.component').then((m) => m.DraftsComponent),
      },
      {
        path: `${AppPaths.ORDERS}/:${ORDER_ID_PARAMETER}`,
        canDeactivate: [kcUnsavedInputGuard],
        loadComponent: () => import('./presentation/workplace/draft-card/draft-card.component').then((m) => m.DraftCardComponent),
      },
      {
        path: AppPaths.FILED,
        loadComponent: () => import('./presentation/workplace/filed/filed.component').then((m) => m.FiledComponent),
      },
      {
        path: AppPaths.SETTINGS,
        canDeactivate: [kcUnsavedInputGuard],
        loadComponent: () => import('./presentation/workplace/settings/settings.component').then((m) => m.SettingsComponent),
      },
      {
        path: AppPaths.PROFILE,
        canDeactivate: [kcUnsavedInputGuard],
        loadComponent: () => import('./presentation/workplace/profile/profile.component').then((m) => m.ProfileComponent),
      },
      {
        path: AppPaths.HELP,
        loadComponent: () => import('./presentation/workplace/help/help.component').then((m) => m.HelpComponent),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
