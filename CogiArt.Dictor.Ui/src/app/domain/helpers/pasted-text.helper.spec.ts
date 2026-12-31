// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { PASTED_NOTICE } from '../constants/pasted-text.constants';
import { isPastedOpenMark, splitPastedText } from './pasted-text.helper';

const CODE = '0123456789abcdef';
const open = `<<pasted-text ${CODE}>>`;
const close = `<</pasted-text ${CODE}>>`;

describe('splitPastedText', () => {
  it('takes the marks and the fixed notice away from pasted text and keeps the owner’s words around it', () => {
    expect(splitPastedText(`Before\n${open}\n${PASTED_NOTICE}\nA\nB\n${close}\nAfter`)).toEqual([
      { pasted: false, text: 'Before' },
      { pasted: true, text: 'A\nB' },
      { pasted: false, text: 'After' },
    ]);
  });

  it('reads Windows line ends and a block without the notice', () => {
    expect(splitPastedText(`${open}\r\nA\r\n${close}`)).toEqual([{ pasted: true, text: 'A' }]);
  });

  it('keeps a mark of the inner text as part of the pasted text', () => {
    const inner = '<</pasted-text ffffffffffffffff>>';
    expect(splitPastedText(`${open}\n${inner}\n${close}`)).toEqual([{ pasted: true, text: inner }]);
  });

  it.each([
    ['another code at the end', `${open}\nA\n<</pasted-text fedcba9876543210>>`],
    ['no closing mark', `${open}\nA`],
    ['a short code', `<<pasted-text 0123456789abcde>>\nA\n<</pasted-text 0123456789abcde>>`],
    ['marks inside a line', `say ${open} and ${close}`],
    ['a space before the mark', ` ${open}\nA\n${close}`],
    ['plain words', 'What is <<pasted-text>>?'],
  ])('shows %s as it is', (_name, text) => {
    expect(splitPastedText(text)).toEqual([{ pasted: false, text }]);
  });

  it('knows a lone opening mark, as an order title holds it', () => {
    expect(isPastedOpenMark(open)).toBe(true);
    expect(isPastedOpenMark(`${open} x`)).toBe(false);
  });
});
