// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { markdownBlocks } from './markdown-blocks.helper';

describe('markdownBlocks', () => {
  it('splits headings, paragraphs, lists, quotes, code, tables and rules', () => {
    const text = [
      '# Login-Seite lädt langsam',
      '',
      'Die Seite braucht',
      'über zehn Sekunden.',
      '',
      '## Schritte',
      '1. Öffnen',
      '2. Warten',
      '',
      '- Chrome',
      '- Edge',
      '> Zitat',
      '```',
      '<script>alert(1)</script>',
      '```',
      '| A | B |',
      '|---|---|',
      '---',
    ].join('\n');

    expect(markdownBlocks(text)).toEqual([
      { kind: 'heading', level: 1, lines: ['Login-Seite lädt langsam'] },
      { kind: 'paragraph', level: 0, lines: ['Die Seite braucht', 'über zehn Sekunden.'] },
      { kind: 'heading', level: 2, lines: ['Schritte'] },
      { kind: 'numbers', level: 0, lines: ['Öffnen', 'Warten'] },
      { kind: 'bullets', level: 0, lines: ['Chrome', 'Edge'] },
      { kind: 'quote', level: 0, lines: ['Zitat'] },
      { kind: 'code', level: 0, lines: ['<script>alert(1)</script>'] },
      { kind: 'table', level: 0, lines: ['| A | B |', '|---|---|'] },
      { kind: 'rule', level: 0, lines: [] },
    ]);
  });

  it('keeps an unclosed fence as code to the end and reads CRLF line ends', () => {
    expect(markdownBlocks('Text\r\n```\ncode')).toEqual([
      { kind: 'paragraph', level: 0, lines: ['Text'] },
      { kind: 'code', level: 0, lines: ['code'] },
    ]);
  });

  it('gives no block for an empty text', () => {
    expect(markdownBlocks('\n\n')).toEqual([]);
  });
});
