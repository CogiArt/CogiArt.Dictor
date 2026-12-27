// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Accepts a return URL after sign-in only when it is a path inside the app; anything else (missing, protocol-relative,
 * absolute, with a backslash or a control character, undecodable, or the sign-in, setup, return and confirmation pages themselves) leads to
 * the start page. The value is checked as given and once more after one round of percent-decoding, so an encoded "//" or
 * "\" does not slip through. Also knows the two docked pages (the input bar and the chat panel), which never open the sign-in page inside themselves.
 * The one exception among these pages is the way back to a confirmation exactly as the library names it (kcConfirmIsReturnAddress).
 * @param raw - The returnUrl query parameter
 */
import { kcConfirmIsReturnAddress } from '@cogiart/common/confirm';
import { BAR_URL, CONFIRM_URL, DEFAULT_SIGNED_IN_URL, FROM_HOUSE_URL, LOGIN_URL, PANEL_URL, SETUP_URL } from '../constants/app-paths.constants';

const PATH_END = /[?#;]/;
const TRAILING_SLASHES = /\/+$/;
const SECOND_CHARACTER_UNSAFE = /^\/(?:[/\\]|%2f|%5c)/i;
const BACKSLASH = '\\';
const FIRST_PRINTABLE_CODE = 0x20;
const DELETE_CODE = 0x7f;
const ROOT_PATH = '/';

const hasControlCharacterOrBackslash = (value: string): boolean =>
  [...value].some((character) => {
    const code = character.charCodeAt(0);
    return character === BACKSLASH || code < FIRST_PRINTABLE_CODE || code === DELETE_CODE;
  });

const decodeOnce = (value: string): string | null => {
  try {
    return decodeURIComponent(value);
  } catch {
    return null;
  }
};

const isSafeInAppPath = (value: string): boolean =>
  value.startsWith(ROOT_PATH) && !SECOND_CHARACTER_UNSAFE.test(value) && !hasControlCharacterOrBackslash(value);

export function isAuthPageUrl(url: string): boolean {
  const path = url.split(PATH_END)[0].replace(TRAILING_SLASHES, '').toLowerCase();
  return path === LOGIN_URL || path === SETUP_URL || path === FROM_HOUSE_URL || isConfirmPageUrl(url);
}

/** The confirmation in its own window: signed out, the app never moves it to the sign-in; its page does that itself, with its own way back. */
export function isConfirmPageUrl(url: string): boolean {
  return url.split(PATH_END)[0].replace(TRAILING_SLASHES, '').toLowerCase() === CONFIRM_URL;
}

export function isDockedPageUrl(url: string): boolean {
  const path = url.split(PATH_END)[0].replace(TRAILING_SLASHES, '').toLowerCase();
  return path === BAR_URL || path === PANEL_URL;
}

export function isPanelPageUrl(url: string): boolean {
  return url.split(PATH_END)[0].replace(TRAILING_SLASHES, '').toLowerCase() === PANEL_URL;
}

export function safeReturnUrl(raw: string | null | undefined): string {
  if (!raw) return DEFAULT_SIGNED_IN_URL;
  const decoded = decodeOnce(raw);
  if (decoded === null || !isSafeInAppPath(raw) || !isSafeInAppPath(decoded)) return DEFAULT_SIGNED_IN_URL;
  if (isAuthPageUrl(raw) || isAuthPageUrl(decoded)) return kcConfirmIsReturnAddress(raw) ? raw : DEFAULT_SIGNED_IN_URL;
  return raw;
}
