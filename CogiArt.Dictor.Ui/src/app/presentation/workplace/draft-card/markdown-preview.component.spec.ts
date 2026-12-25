// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { TestBed } from '@angular/core/testing';
import { TranslateModule } from '@ngx-translate/core';
import { MarkdownPreviewComponent } from './markdown-preview.component';

const MAIL = '**An:** info@muster.invalid\n**Betreff:** Termin\n\nGuten Tag\n\n- eins\n- zwei';

const HOSTILE = [
  '<img src="https://bad.invalid/a.png" onerror="alert(1)">',
  '<script>alert(1)</script>',
  '<a href="https://bad.invalid/b">anchor</a> <iframe src="https://bad.invalid/c"></iframe>',
  '![picture](https://bad.invalid/d.png) [click](javascript:alert(1)) [site](https://bad.invalid/e)',
  '<https://bad.invalid/f> https://bad.invalid/g',
].join('\n\n');

describe('MarkdownPreviewComponent', () => {
  function render(text: string) {
    TestBed.configureTestingModule({ imports: [MarkdownPreviewComponent, TranslateModule.forRoot()] });
    const fixture = TestBed.createComponent(MarkdownPreviewComponent);
    fixture.componentRef.setInput('text', text);
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    const query = (selector: string) => element.querySelector<HTMLElement>(selector);
    const showText = () => {
      query('#markdown-raw-toggle')!.click();
      fixture.detectChanges();
    };
    return { query, showText };
  }

  it('shows bold marks and lists as formatting, and the exact file text on request', () => {
    const { query, showText } = render(MAIL);
    const view = query('#markdown-view')!;

    expect(Array.from(view.querySelectorAll('strong')).map((node) => node.textContent)).toEqual(['An:', 'Betreff:']);
    expect(Array.from(view.querySelectorAll('li')).map((node) => node.textContent)).toEqual(['eins', 'zwei']);
    expect(view.textContent).not.toContain('**');

    showText();
    expect(query('#markdown-raw')?.textContent).toBe(MAIL);
  });

  it('turns nothing in a draft into a link, a picture, a script or other markup', () => {
    const view = render(HOSTILE).query('#markdown-view')!;

    expect(view.querySelector('a, img, script, iframe, object, embed, form, [href], [src], [srcset], [onerror]')).toBeNull();
    expect(view.textContent).toContain('<script>alert(1)</script>');
    expect(view.textContent).toContain('<img src="https://bad.invalid/a.png" onerror="alert(1)">');
    expect(view.textContent).not.toContain('javascript:alert');
  });

  it('notes that the formatted view hides something, and shows the exact text without the note', () => {
    const { query, showText } = render('Siehe [Portal](https://muster.invalid/login).');

    expect(query('#markdown-hidden-note')).not.toBeNull();

    showText();
    expect(query('#markdown-hidden-note')).toBeNull();
    expect(query('#markdown-raw')?.textContent).toContain('https://muster.invalid/login');
  });

  it.each([
    ['a surplus table cell', 'A | B\n--- | ---\n1 | 2 | geheim', 'geheim'],
    ['a quote', 'Guten Tag\n\n> Zitat', '>'],
    ['a rule of hyphens', 'oben\n\n---\n\nunten', '-'],
    ['a rule of stars', 'oben\n\n* * *\n\nunten', '*'],
    ['a rule of underscores', 'oben\n\n___\n\nunten', '_'],
    ['the language of a code fence', '```geheim\ncode\n```', 'geheim'],
    ['an empty code fence', 'Text\n\n```\n```', '`'],
    ['a link address', '[Portal](https://muster.invalid)', 'muster.invalid'],
    ['an image address', '![Bild](https://muster.invalid/a.png)', 'muster.invalid'],
    ['a heading mark', '# Titel', '#'],
    ['a heading without text', 'Text\n\n#  \n\nText', '#'],
    ['stars between digits', 'Summe 5*3*2', '*'],
    ['double stars between digits', 'Summe 2**3**4', '*'],
    ['stars of file patterns', 'Dateien (*.txt,*.pdf)', '*'],
    ['stars around a path', 'Ordner **/bin/** leeren', '*'],
    ['a star after a backslash', 'Text \\*so*', '*'],
    ['a renumbered item', '1. eins\n3. drei', '3'],
    ['a leading zero', '01. eins', '0'],
    ['a round bracket after a number', '1) eins', ')'],
    ['a list item without text', '- eins\n- \n- drei', '-'],
    ['a plus sign at the start of a line', '+ 41 44 000 00 00', '+'],
    ['a minus sign before an amount', '- 500 CHF', '-'],
    ['an indented line', 'Text\n    eingerückt', '    '],
  ])('gives the note for %s, which the formatted view drops', (_, text, hidden) => {
    const { query } = render(text);

    expect(query('#markdown-view')?.textContent).not.toContain(hidden);
    expect(query('#markdown-hidden-note')).not.toBeNull();
  });

  it.each([
    ['a nested numbered item', '1. eins\n   1. innen\n2. zwei'],
    ['a tilde fence', '~~~\ncode\n~~~'],
    ['a square bracket', 'Text [Datum]'],
  ])('gives the note in doubt for %s', (_, text) => {
    expect(render(text).query('#markdown-hidden-note')).not.toBeNull();
  });

  it.each([
    ['a mail with bold marks and a list', MAIL],
    ['a mail with Windows line ends', MAIL.replaceAll('\n', '\r\n')],
    ['a numbered list', 'Guten Tag\n\n1. eins\n2. zwei\n\nFreundliche Grüsse\n-- \nMuster AG'],
    ['characters that stay text', 'Am 24. Dezember, 5 * 3 - 2 = 13, a_b_c, C:\\Daten, &amp; #1 (bitte) https://muster.invalid'],
  ])('gives no note for %s', (_, text) => {
    expect(render(text).query('#markdown-hidden-note')).toBeNull();
  });
});
