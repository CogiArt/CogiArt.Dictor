// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Turns a failed API call into the i18n key of its message: the code of a {code, reason} refusal (and for modelFailed its failure
 * kind), a validation answer (400 with ProblemDetails), a body over the limit (413), an empty 404 of a plain GET, no answer at all,
 * or else the generic message.
 * Also tells whether a refusal is roundConflict, so a page can reload the order, and gives the file name of a refused attachment
 * (the reason of an attachment refusal).
 * @param error - What the HTTP call failed with
 */
import { HttpErrorResponse } from '@angular/common/http';
import {
  GENERIC_ERROR_KEY,
  MODEL_FAILED_ERROR_KEY,
  MODEL_FAILURE_KEYS,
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

export function apiErrorKey(error: unknown): string {
  const refusal = refusalOf(error);
  if (refusal !== null) {
    if (refusal.code === MODEL_FAILED_CODE) return modelFailureKey(refusal.reason);
    return REFUSAL_CODE_KEYS[refusal.code] ?? GENERIC_ERROR_KEY;
  }
  if (!(error instanceof HttpErrorResponse)) return GENERIC_ERROR_KEY;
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
