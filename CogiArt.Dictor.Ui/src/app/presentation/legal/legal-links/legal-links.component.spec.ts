// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SOURCE_CODE_URL } from '../../../domain/constants/source-code.constants';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { FooterComponent } from '../../surface/footer/footer.component';
import { LegalLinksComponent } from './legal-links.component';

describe('LegalLinksComponent', () => {
  afterEach(() => TestBed.resetTestingModule());

  const render = async (prefix: string): Promise<HTMLElement> => {
    TestBed.configureTestingModule({ imports: [LegalLinksComponent], providers: [provideRouter([]), englishTranslation()] });
    useEnglish();
    const fixture = TestBed.createComponent(LegalLinksComponent);
    fixture.componentRef.setInput('idPrefix', prefix);
    fixture.detectChanges();
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  };

  it.each(['footer', 'login', 'setup'])('gives the %s links their ids, targets and texts', async (prefix) => {
    const host = await render(prefix);
    const imprint = host.querySelector(`#${prefix}-imprint-link`) as HTMLAnchorElement;
    const privacy = host.querySelector(`#${prefix}-privacy-link`) as HTMLAnchorElement;
    const source = host.querySelector(`#${prefix}-source-code-link`) as HTMLAnchorElement;

    expect(imprint.getAttribute('href')).toBe('/imprint');
    expect(privacy.getAttribute('href')).toBe('/privacy');
    expect(source.getAttribute('href')).toBe(SOURCE_CODE_URL);
    expect(source.getAttribute('target')).toBe('_blank');
    expect(source.getAttribute('rel')).toBe('noopener noreferrer');
    expect([imprint, privacy, source].map((link) => link.textContent?.trim())).toEqual(['Legal notice', 'Privacy policy', 'Source code (AGPL-3.0)']);
  });

  it('puts the links into the footer', async () => {
    TestBed.configureTestingModule({ imports: [FooterComponent], providers: [provideRouter([]), englishTranslation()] });
    useEnglish();
    const fixture = TestBed.createComponent(FooterComponent);
    fixture.detectChanges();
    const host = fixture.nativeElement as HTMLElement;

    expect(host.querySelector('footer #footer-imprint-link')).not.toBeNull();
    expect(host.querySelector('footer #footer-privacy-link')).not.toBeNull();
    expect(host.querySelector('footer #footer-source-code-link')).not.toBeNull();
  });
});
