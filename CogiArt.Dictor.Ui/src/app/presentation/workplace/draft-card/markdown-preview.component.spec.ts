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

  it('says that the formatted view hides the addresses of links, and shows them in the text view', () => {
    const { query, showText } = render('Siehe [Portal](https://muster.invalid/login).');

    expect(query('#markdown-link-note')).not.toBeNull();

    showText();
    expect(query('#markdown-link-note')).toBeNull();
    expect(query('#markdown-raw')?.textContent).toContain('https://muster.invalid/login');
  });

  it('gives no note about links for a text without any', () => {
    expect(render('Text [Datum] (bitte) https://muster.invalid').query('#markdown-link-note')).toBeNull();
  });
});
