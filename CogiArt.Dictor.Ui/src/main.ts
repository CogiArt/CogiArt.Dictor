// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <reference types="@angular/localize" />

/**
 * Starts the Dictor web UI with zone-based change detection (as CogiArt.Auditus.Ui does).
 */
import { provideZoneChangeDetection } from '@angular/core';
import { kcStartApp } from '@cogiart/common/frame/outside';
import { AppComponent } from './app/app.component';
import { appConfig } from './app/app.config';

kcStartApp(AppComponent, { ...appConfig, providers: [provideZoneChangeDetection(), ...appConfig.providers] }, { panelOutside: true })
  .catch((error: unknown) => console.error(error));
