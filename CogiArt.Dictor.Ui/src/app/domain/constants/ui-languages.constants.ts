// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The UI languages Dictor ships texts for (German, English, French, Italian) and the language of its own language file when an unknown one is asked
 * for. Choosing, applying and storing the UI language is done by CogiArt.Common (LanguageService, PreferenceSyncService).
 */
import type { UiLanguage } from '@cogiart/common/core';

export const CORE_LANGUAGES: readonly UiLanguage[] = ['de', 'en', 'fr', 'it'];
export const DEFAULT_LANGUAGE: UiLanguage = 'de';
