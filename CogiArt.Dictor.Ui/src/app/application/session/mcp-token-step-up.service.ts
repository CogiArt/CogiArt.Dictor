// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The step-up before an MCP token is created. The token card of CogiArt.Common has no step-up form of its own: when the API answers the
 * creation with 403 and X-Kc-Fresh-Sign-In, Dictor tells the library it handles that error itself (KC_ERROR_HANDLED_BY_APP, so the
 * card shows no generic text) and opens its step-up panel next to the card. Only that one refusal is taken; every other error, also a
 * fresh-sign-in refusal of another route, stays with the library. The check has one side effect on purpose: claiming the refusal opens
 * the panel (the library calls it exactly where it would show its own text). The path must be exactly /api/mcp/tokens.
 * @param requested - True while the step-up panel next to the token card is open
 * @param handles - The KC_ERROR_HANDLED_BY_APP check: true (and the panel opens) for a fresh-sign-in refusal of the token creation
 */
import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, signal } from '@angular/core';
import { authFailure } from '@cogiart/common/auth';
import { ApiRoutes } from '../../domain/constants/api-routes.constants';

const RELATIVE_URL_BASE = 'http://relative.invalid';

@Injectable({ providedIn: 'root' })
export class McpTokenStepUpService {
  readonly requested = signal(false);

  handles(error: unknown): boolean {
    if (!(error instanceof HttpErrorResponse) || !isTokenCreation(error) || !authFailure(error).freshSignInRequired) return false;
    this.requested.set(true);
    return true;
  }

  close(): void {
    this.requested.set(false);
  }
}

function isTokenCreation(error: HttpErrorResponse): boolean {
  return error.url !== null && new URL(error.url, RELATIVE_URL_BASE).pathname === ApiRoutes.MCP_TOKENS;
}
