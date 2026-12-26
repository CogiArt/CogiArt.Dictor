// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Turns a failed API call into the i18n key of its message: the code of a {code, reason} refusal (and for modelFailed its failure
 * kind; a missing model names the card of the settings by its present title), a refusal to a restricted session (403 with
 * X-Kc-Restricted: recovery, the library's text for the kind of the session), a validation answer (400 with ProblemDetails), a body
 * over the limit (413), an empty 404 of a plain GET, no answer at all, or else the generic message.
 * Also tells whether a refusal is roundConflict (or, for a draft, any stale-draft refusal), so a page can reload the order, whether a
 * revision waits for the owner's consent to send values typed in for placeholders to the model (also when it was not given in Dictor's own window), and gives the file name of a refused attachment
 * (the reason of an attachment refusal), and the seconds of a Retry-After answer (at least 1).
 * @param error - What the HTTP call failed with
 */
import { HttpErrorResponse } from '@angular/common/http';
import { isRecoveryRestricted, kcSessionKind, KcSessionKindValue, restrictedErrorKey } from '@cogiart/common/core';
import {
  GENERIC_ERROR_KEY,
  MODEL_FAILED_ERROR_KEY,
  MODEL_FAILURE_KEYS,
  NO_MODEL_AT_HOUSE_ERROR_KEY,
  NO_MODEL_ERROR_KEY,
  NOT_FOUND_ERROR_KEY,
  REFUSAL_CODE_KEYS,
  ROUND_CONFLICT_CODE,
  TOO_LARGE_ERROR_KEY,
  UNREACHABLE_ERROR_KEY,
  VALIDATION_ERROR_KEY,
} from '../../domain/constants/error-keys.constants';
import { HttpStatus } from '../../domain/constants/http-status.constants';
import { ApiRefusal } from '../../domain/models/orders/api-refusal.interface';

const MODEL_FAILED_CODE = 'modelFailed';
const HASH_MISMATCH_CODE = 'hashMismatch';
const NOT_FILLABLE_CODE = 'notFillable';
const INSERTED_VALUES_CONFIRM_CODE = 'insertedValuesConfirm';
const STEP_HEADER = 'X-Kc-Fresh-Sign-In';
const STEP_ON_OWN_PAGE = 'own-page';
const RETRY_AFTER_HEADER = 'Retry-After';
const DEFAULT_RETRY_SECONDS = 1;

function refusalOf(error: unknown): ApiRefusal | null {
  if (!(error instanceof HttpErrorResponse)) return null;
  const body: unknown = error.error;
  if (typeof body !== 'object' || body === null || !('code' in body) || typeof body.code !== 'string') return null;
  const reason = 'reason' in body && typeof body.reason === 'string' ? body.reason : null;
  return { code: body.code, reason };
}

export function modelFailureKey(kind: string | null): string {
  return (kind !== null ? MODEL_FAILURE_KEYS[kind] : undefined) ?? MODEL_FAILED_ERROR_KEY;
}

function refusalKey(code: string): string {
  const key = REFUSAL_CODE_KEYS[code] ?? GENERIC_ERROR_KEY;
  return key === NO_MODEL_ERROR_KEY && kcSessionKind() !== KcSessionKindValue.OWN ? NO_MODEL_AT_HOUSE_ERROR_KEY : key;
}

export function apiErrorKey(error: unknown): string {
  const refusal = refusalOf(error);
  if (refusal !== null) {
    if (refusal.code === MODEL_FAILED_CODE) return modelFailureKey(refusal.reason);
    return refusalKey(refusal.code);
  }
  if (!(error instanceof HttpErrorResponse)) return GENERIC_ERROR_KEY;
  if (isRecoveryRestricted(error)) return restrictedErrorKey();
  if (error.status === HttpStatus.UNREACHABLE) return UNREACHABLE_ERROR_KEY;
  if (error.status === HttpStatus.BAD_REQUEST) return VALIDATION_ERROR_KEY;
  if (error.status === HttpStatus.NOT_FOUND) return NOT_FOUND_ERROR_KEY;
  if (error.status === HttpStatus.PAYLOAD_TOO_LARGE) return TOO_LARGE_ERROR_KEY;
  return GENERIC_ERROR_KEY;
}

export function refusedFileName(error: unknown): string | null {
  const refusal = refusalOf(error);
  return refusal !== null && refusal.code !== MODEL_FAILED_CODE ? refusal.reason : null;
}

export function isRoundConflict(error: unknown): boolean {
  return refusalOf(error)?.code === ROUND_CONFLICT_CODE;
}

export function needsInsertedValuesConsent(error: unknown): boolean {
  const notGiven =
    error instanceof HttpErrorResponse && error.status === HttpStatus.FORBIDDEN && error.headers.get(STEP_HEADER) === STEP_ON_OWN_PAGE;
  return notGiven || refusalOf(error)?.code === INSERTED_VALUES_CONFIRM_CODE;
}

export function isStaleDraft(error: unknown): boolean {
  const code = refusalOf(error)?.code;
  return code === ROUND_CONFLICT_CODE || code === HASH_MISMATCH_CODE || code === NOT_FILLABLE_CODE;
}

export function retryAfterSeconds(error: unknown): number {
  const seconds = error instanceof HttpErrorResponse ? Number(error.headers.get(RETRY_AFTER_HEADER)) : Number.NaN;
  return Number.isFinite(seconds) && seconds > 0 ? Math.ceil(seconds) : DEFAULT_RETRY_SECONDS;
}
