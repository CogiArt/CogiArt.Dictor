// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Copies a text to the clipboard and tells whether it worked (false when the browser refuses or has no clipboard). Nothing is kept.
 * @param text - The text to copy; null copies nothing
 */
export async function copyText(text: string | null): Promise<boolean> {
  if (text === null || typeof navigator === 'undefined' || navigator.clipboard === undefined) return false;
  try {
    await navigator.clipboard.writeText(text);
    return true;
  } catch {
    return false;
  }
}
