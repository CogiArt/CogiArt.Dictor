// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The text of every refusal the API can give: the code of a {code, reason} body, the failure kind of a failed model call (reason of
 * modelFailed and error of the model test), and the statuses without a code. Keys are written out in full, so the i18n guard sees them.
 */
export const GENERIC_ERROR_KEY = 'errors.generic';
export const UNREACHABLE_ERROR_KEY = 'errors.unreachable';
export const NOT_FOUND_ERROR_KEY = 'errors.not-found';
export const VALIDATION_ERROR_KEY = 'errors.validation';
export const TOO_LARGE_ERROR_KEY = 'errors.too-large';
export const SETUP_DONE_ERROR_KEY = 'errors.setup-done';
export const WRONG_PASSWORD_ERROR_KEY = 'errors.wrong-password';
export const SETUP_FIRST_ERROR_KEY = 'errors.setup-first';
export const MODEL_FAILED_ERROR_KEY = 'errors.model-failed';
export const LOGIN_BRAKED_ERROR_KEY = 'errors.login-braked';
export const WRONG_PASSWORD_OR_CODE_ERROR_KEY = 'errors.wrong-password-or-code';
export const CODE_MISSING_ERROR_KEY = 'errors.code-missing';
export const NO_MODEL_ERROR_KEY = 'errors.no-model';
export const NO_MODEL_AT_HOUSE_ERROR_KEY = 'errors.no-model-house';

export const REFUSAL_CODE_KEYS: Readonly<Record<string, string>> = {
  notFound: NOT_FOUND_ERROR_KEY,
  unknownTemplate: 'errors.unknown-template',
  emptyText: 'errors.empty-text',
  hashMismatch: 'errors.hash-mismatch',
  notReleasable: 'errors.not-releasable',
  notDiscardable: 'errors.not-discardable',
  orderReleased: 'errors.order-released',
  roundConflict: 'errors.round-conflict',
  noModel: NO_MODEL_ERROR_KEY,
  modelFailed: MODEL_FAILED_ERROR_KEY,
  invalidLanguage: 'errors.invalid-language',
  invalidCountry: 'errors.invalid-country',
  attachmentType: 'errors.attachment-type',
  attachmentTooLarge: 'errors.attachment-too-large',
  tooManyAttachments: 'errors.too-many-attachments',
  attachmentUnreadable: 'errors.attachment-unreadable',
  attachmentEmpty: 'errors.attachment-empty',
  attachmentsNeedModel: 'errors.attachments-need-model',
  attachmentBusy: 'errors.attachment-busy',
  notFillable: 'errors.not-fillable',
  senderUnavailable: 'errors.sender-unavailable',
  placeholderValueInvalid: 'errors.placeholder-value-invalid',
  insertedValues: 'errors.inserted-values',
  insertedValuesConfirm: 'errors.inserted-values-confirm',
};

export const MODEL_FAILURE_KEYS: Readonly<Record<string, string>> = {
  Unauthorized: 'errors.model-unauthorized',
  NotFound: 'errors.model-not-found',
  RateLimited: 'errors.model-rate-limited',
  Unreachable: 'errors.model-unreachable',
  Timeout: 'errors.model-timeout',
  ProviderError: 'errors.model-provider-error',
  EmptyAnswer: 'errors.model-empty-answer',
  InvalidAnswer: 'errors.model-invalid-answer',
  UnknownCode: 'errors.model-unknown-code',
  OwnValuesUnknown: 'errors.model-own-values-unknown',
};

export const ROUND_CONFLICT_CODE = 'roundConflict';
