// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { readFileSync } from 'fs';
import { join } from 'path';
import { Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { BUILD_INFO_VALUE } from '../../../build-info';
import { routes } from '../../app.routes';
import { AppPaths } from '../../domain/constants/app-paths.constants';
import { SOURCE_CODE_URL } from '../../domain/constants/source-code.constants';
import { SERVER_COMPONENTS, SHELL_COMPONENTS, WEB_COMPONENTS } from '../../domain/constants/third-party-components.constants';
import { englishTranslation, useEnglish } from '../../testing/translation.testing';
import { ImprintComponent } from './imprint/imprint.component';
import { LicenceComponent } from './licence/licence.component';
import { PrivacyComponent } from './privacy/privacy.component';

const render = <T>(component: Type<T>): HTMLElement => {
  TestBed.configureTestingModule({ imports: [component], providers: [provideRouter([]), englishTranslation()] });
  useEnglish();
  const fixture = TestBed.createComponent(component);
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
};

describe('legal pages', () => {
  afterEach(() => TestBed.resetTestingModule());

  it('are public routes outside the shell, so they open without a session', () => {
    for (const path of [AppPaths.IMPRINT, AppPaths.PRIVACY, AppPaths.LICENCE]) {
      const route = routes.find((candidate) => candidate.path === path);
      expect(route, path).toBeDefined();
      expect(route?.canActivate ?? [], path).toEqual([]);
      expect(route?.canMatch ?? [], path).toEqual([]);
    }
    const shellRoute = routes.find((candidate) => candidate.path === '' && candidate.children !== undefined);
    const shellChildren = (shellRoute?.children ?? []).map((child) => child.path);
    expect(shellChildren).not.toContain(AppPaths.IMPRINT);
    expect(routes.findIndex((route) => route.path === AppPaths.IMPRINT)).toBeLessThan(routes.findIndex((route) => route.path === '**'));
  });

  it('keeps the bar outside the shell, which carries the footer, and puts the window inside it', () => {
    const shellRoute = routes.find((candidate) => candidate.path === '' && candidate.children !== undefined);
    const shellChildren = (shellRoute?.children ?? []).map((child) => child.path);
    expect(shellChildren).not.toContain(AppPaths.BAR);
    expect(shellChildren).toContain(AppPaths.WINDOW);
  });

  it('are as high as the area of the frame inside the house, not as the window, so their end can be reached', () => {
    const card = readFileSync(join(process.cwd(), 'src/app/presentation/auth/_auth-card.scss'), 'utf8');

    expect(card).toMatch(/:host-context\(\.surface-app\) \{\s*display: block;\s*height: 100%;\s*\}\s*:host-context\(\.surface-app\) \.background \{\s*height: 100%;/);
  });

  it('breaks a long name of a component, so the licence page never scrolls sideways', () => {
    const styles = readFileSync(join(process.cwd(), 'src/app/presentation/legal/licence/licence.component.scss'), 'utf8');

    expect(styles).toMatch(/td:first-child \{\s*overflow-wrap: anywhere;/);
  });

  it('names Klacks Software as a sole proprietorship, never a company with a UID', () => {
    const text = render(ImprintComponent).textContent ?? '';
    expect(text).toContain('Klacks Software');
    expect(text).toContain('Heribert Gasparoli, owner');
    expect(text).not.toMatch(/GmbH|UID|CHE-/);
    expect(text).toContain('Liability for the Dictor software');
  });

  it('names the running version, links its source code and lists the licences of the components', () => {
    const host = render(LicenceComponent);
    expect(host.querySelector('#licence-version')?.textContent).toContain(BUILD_INFO_VALUE.version);
    expect((host.querySelector('#licence-source-code-link') as HTMLAnchorElement).getAttribute('href')).toBe(SOURCE_CODE_URL);
    expect(host.querySelectorAll('#licence-web tbody tr')).toHaveLength(WEB_COMPONENTS.length);
    expect(host.querySelectorAll('#licence-server tbody tr')).toHaveLength(SERVER_COMPONENTS.length);
    expect(host.querySelectorAll('#licence-shell tbody tr')).toHaveLength(SHELL_COMPONENTS.length);
    expect(host.textContent).toContain('PdfPig');
    expect(host.textContent).toContain('ModelContextProtocol.AspNetCore');
    expect(host.textContent).toContain('AGPL-3.0-only');
  });

  it('describes the attachments and what goes to the model provider', () => {
    const text = render(PrivacyComponent).textContent ?? '';
    expect(text).toContain('extracted text');
    expect(text).toContain('dictor_session');
    expect(text).toContain('never sends anything on your behalf');
  });

  it('describes the external AI tools (MCP) in their own numbered section and renumbers the sections after it', () => {
    const host = render(PrivacyComponent);
    const titles = [...host.querySelectorAll('h2')].map((title) => title.textContent?.trim() ?? '');
    expect(titles).toEqual([
      '1. Controller',
      '2. Where the data lies',
      '3. What Dictor never does',
      '4. What goes to the AI provider',
      '5. Speech input (dictation)',
      '6. External AI tools (MCP)',
      '7. Other connections to the outside',
      '8. Cookies and browser storage',
      '9. How long data stays',
      '10. Questions and access',
      '11. Changes',
    ]);
    const text = host.textContent ?? '';
    expect(text).toContain('If you connect an external AI tool (section 6), that tool can read order texts and drafts');
    expect(text).toContain('of attachments, only the file name');
    expect(text).toContain('fingerprint (SHA-256)');
    expect(text).toContain('30 days after their expiry or revocation');
    expect(text).toContain('the tool connects to Dictor, and only on this computer');
  });
});
