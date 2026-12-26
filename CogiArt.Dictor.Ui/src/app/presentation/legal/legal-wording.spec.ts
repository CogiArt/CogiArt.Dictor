// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import de from '../../../assets/i18n/de.json';
import en from '../../../assets/i18n/en.json';
import fr from '../../../assets/i18n/fr.json';
import it_ from '../../../assets/i18n/it.json';

const OLD_CLAIM = /Weil alle Daten|Since all data|Comme toutes les données|Poiché tutti i dati/;
const LANGUAGES: readonly Record<string, string>[] = [de, en, fr, it_];
const withoutNumber = (title: string): string => title.replace(/^\d+\.\s*/, '');

describe('where the data lies', () => {
  it('claims only the stored data and names the parts of the page that say what is sent', () => {
    for (const texts of LANGUAGES) {
      const rights = texts['privacy.rights-text'];
      expect(rights).not.toMatch(OLD_CLAIM);
      expect(rights).toContain(withoutNumber(texts['privacy.model-title']));
      expect(rights).toContain(withoutNumber(texts['privacy.speech-title']));
    }
  });
});
