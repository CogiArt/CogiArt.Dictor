// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Sets the background mark of CogiArt.Common on every request started inside BackgroundRequestsService.run; the library's
 * kcBackgroundInterceptor, which runs after this one, turns the mark into the request header.
 */
import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { KC_BACKGROUND_REQUEST } from '@cogiart/common/core';
import { BackgroundRequestsService } from './background-requests.service';

export const backgroundRequestsInterceptor: HttpInterceptorFn = (request, next) =>
  inject(BackgroundRequestsService).active
    ? next(request.clone({ context: request.context.set(KC_BACKGROUND_REQUEST, true) }))
    : next(request);
