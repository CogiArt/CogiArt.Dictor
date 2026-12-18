// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

export type DisplayNameKind = 'language' | 'region';

/**
 * The name of a language or a country in the UI language, from the browser (Intl.DisplayNames), so a new document language or
 * country needs no text in the language files. A code the browser does not know is shown as it is.
 * @param code - An ISO 639-1 language code (de) or an ISO 3166-1 alpha-2 country code (CH)
 * @param kind - language or region
 * @param uiLanguage - The UI language the name is written in
 */
export function displayName(code: string, kind: DisplayNameKind, uiLanguage: string): string {
  try {
    return new Intl.DisplayNames([uiLanguage], { type: kind, fallback: 'code' }).of(code) ?? code;
  } catch {
    return code;
  }
}

/**
 * The codes with their names in the UI language, sorted by name.
 * @param codes - Language or country codes
 * @param kind - language or region
 * @param uiLanguage - The UI language of names and sort order
 */
export function byDisplayName(codes: readonly string[], kind: DisplayNameKind, uiLanguage: string): { code: string; name: string }[] {
  return codes
    .map((code) => ({ code, name: displayName(code, kind, uiLanguage) }))
    .sort((left, right) => left.name.localeCompare(right.name, uiLanguage));
}
