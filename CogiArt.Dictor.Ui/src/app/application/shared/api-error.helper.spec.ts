// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { KcSessionKind, KcSessionKindValue, KcSessionRestrictionService } from '@cogiart/common/core';
import { apiErrorKey, isRoundConflict, isStaleDraft, modelFailureKey, needsInsertedValuesConsent, retryAfterSeconds } from './api-error.helper';

const refusal = (status: number, code: string, reason: string | null = null): HttpErrorResponse =>
  new HttpErrorResponse({ status, error: { code, reason } });

describe('apiErrorKey', () => {
  it.each([
    [404, 'notFound', 'errors.not-found'],
    [400, 'emptyText', 'errors.empty-text'],
    [503, 'attachmentBusy', 'errors.attachment-busy'],
    [409, 'hashMismatch', 'errors.hash-mismatch'],
    [409, 'notReleasable', 'errors.not-releasable'],
    [409, 'roundConflict', 'errors.round-conflict'],
    [409, 'noModel', 'errors.no-model'],
    [400, 'invalidLanguage', 'errors.invalid-language'],
  ])('maps a %i refusal with code %s to %s', (status, code, key) => {
    expect(apiErrorKey(refusal(status, code))).toBe(key);
  });

  it('maps modelFailed by its failure kind, and an unknown kind to the general model message', () => {
    expect(apiErrorKey(refusal(502, 'modelFailed', 'Unauthorized'))).toBe('errors.model-unauthorized');
    expect(apiErrorKey(refusal(502, 'modelFailed', 'InvalidAnswer'))).toBe('errors.model-invalid-answer');
    expect(apiErrorKey(refusal(502, 'modelFailed', 'UnknownCode'))).toBe('errors.model-unknown-code');
    expect(apiErrorKey(refusal(502, 'modelFailed', 'OwnValuesUnknown'))).toBe('errors.model-own-values-unknown');
    expect(apiErrorKey(refusal(502, 'modelFailed', 'Martian'))).toBe('errors.model-failed');
    expect(modelFailureKey(null)).toBe('errors.model-failed');
    expect(modelFailureKey('Timeout')).toBe('errors.model-timeout');
  });

  it('maps a validation answer, a too large body, no answer and anything else', () => {
    expect(apiErrorKey(new HttpErrorResponse({ status: 400, error: { title: 'x', errors: {} } }))).toBe('errors.validation');
    expect(apiErrorKey(new HttpErrorResponse({ status: 413 }))).toBe('errors.too-large');
    expect(apiErrorKey(new HttpErrorResponse({ status: 404 }))).toBe('errors.not-found');
    expect(apiErrorKey(new HttpErrorResponse({ status: 0 }))).toBe('errors.unreachable');
    expect(apiErrorKey(new HttpErrorResponse({ status: 500 }))).toBe('errors.generic');
    expect(apiErrorKey(refusal(409, 'somethingNew'))).toBe('errors.generic');
    expect(apiErrorKey(new Error('x'))).toBe('errors.generic');
  });

  it('maps the refusal to a session opened with a recovery code to the library text, and a plain 403 to the generic one', () => {
    const restricted = new HttpErrorResponse({ status: 403, headers: new HttpHeaders({ 'X-Kc-Restricted': 'recovery' }) });

    expect(apiErrorKey(restricted)).toBe('errors.recovery-restricted');
    expect(apiErrorKey(new HttpErrorResponse({ status: 403 }))).toBe('errors.generic');
  });

  it.each<[KcSessionKind, string, string]>([
    [KcSessionKindValue.HOUSE, 'errors.recovery-restricted-house', 'errors.no-model-house'],
    [KcSessionKindValue.EMERGENCY_LINK, 'errors.recovery-restricted-emergency-link', 'errors.no-model-house'],
  ])('names the right reason and card in a session of the kind %s', (kind, restrictedKey, noModelKey) => {
    TestBed.inject(KcSessionRestrictionService).setKind(kind);

    expect(apiErrorKey(new HttpErrorResponse({ status: 403, headers: new HttpHeaders({ 'X-Kc-Restricted': 'recovery' }) }))).toBe(restrictedKey);
    expect(apiErrorKey(refusal(409, 'noModel'))).toBe(noModelKey);
    TestBed.resetTestingModule();
  });

  it('recognises a round conflict', () => {
    expect(isRoundConflict(refusal(409, 'roundConflict'))).toBe(true);
    expect(isRoundConflict(refusal(409, 'hashMismatch'))).toBe(false);
  });
});

describe('isStaleDraft', () => {
  it('is true for the refusals after which the shown draft is out of date', () => {
    expect(isStaleDraft(refusal(409, 'roundConflict'))).toBe(true);
    expect(isStaleDraft(refusal(409, 'hashMismatch'))).toBe(true);
    expect(isStaleDraft(refusal(409, 'notFillable'))).toBe(true);
    expect(isStaleDraft(refusal(400, 'placeholderValueInvalid'))).toBe(false);
  });
});

describe('needsInsertedValuesConsent', () => {
  it('is true only for the consent refusal of a revision', () => {
    expect(needsInsertedValuesConsent(refusal(409, 'insertedValuesConfirm'))).toBe(true);
    expect(needsInsertedValuesConsent(refusal(409, 'insertedValues'))).toBe(false);
    expect(needsInsertedValuesConsent(refusal(409, 'roundConflict'))).toBe(false);
    expect(apiErrorKey(refusal(409, 'insertedValues'))).toBe('errors.inserted-values');
  });

  it('is true when the consent was not given in the own window', () => {
    const own = (step: string): HttpErrorResponse =>
      new HttpErrorResponse({ status: 403, headers: new HttpHeaders({ 'X-Kc-Fresh-Sign-In': step }) });

    expect(needsInsertedValuesConsent(own('own-page'))).toBe(true);
    expect(needsInsertedValuesConsent(own('required'))).toBe(false);
  });
});

describe('retryAfterSeconds', () => {
  const braked = (value: string | null): HttpErrorResponse =>
    new HttpErrorResponse({ status: 429, headers: value === null ? new HttpHeaders() : new HttpHeaders({ 'Retry-After': value }) });

  it('reads the seconds of the sign-in brake', () => {
    expect(retryAfterSeconds(braked('8'))).toBe(8);
    expect(retryAfterSeconds(braked('2.5'))).toBe(3);
  });

  it('falls back to one second without a usable header', () => {
    expect(retryAfterSeconds(braked(null))).toBe(1);
    expect(retryAfterSeconds(braked('soon'))).toBe(1);
    expect(retryAfterSeconds(braked('0'))).toBe(1);
    expect(retryAfterSeconds(new Error('x'))).toBe(1);
  });
});
