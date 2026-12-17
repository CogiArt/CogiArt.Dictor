// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * A money amount with two decimals and the currency code, in the number style of the document language (de: Swiss style).
 * @param amount - The amount the API computed
 * @param currency - The ISO 4217 code, such as CHF
 * @param language - The document language, de or en
 */
import { DEFAULT_DOCUMENT_LANGUAGE } from '../constants/document-languages.constants';

const MONEY_DECIMALS = 2;
const LOCALES: Readonly<Record<string, string>> = { de: 'de-CH', en: 'en-GB' };

export function formatMoney(amount: number, currency: string, language: string): string {
  const locale = LOCALES[language] ?? LOCALES[DEFAULT_DOCUMENT_LANGUAGE];
  const number = new Intl.NumberFormat(locale, { minimumFractionDigits: MONEY_DECIMALS, maximumFractionDigits: MONEY_DECIMALS }).format(amount);
  return `${currency} ${number}`.trim();
}
