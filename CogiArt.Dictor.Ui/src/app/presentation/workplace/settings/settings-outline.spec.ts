// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The outline of settings and profile inside the client shell, as in the accepted click model: the section of all apps first, then
 * Dictor's own section in full, and every other installed app as one row.
 */
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { KcShellBridgeService, provideCogiArtCommon } from '@cogiart/common/core';
import { FakeShell, fakeShell } from '@cogiart/common/testing/fake-shell.testing';
import { BehaviorSubject } from 'rxjs';
import { DICTOR_APP_NAME, DICTOR_STORAGE_PREFIX } from '../../../domain/constants/cogiart-common.constants';
import { CORE_LANGUAGES } from '../../../domain/constants/ui-languages.constants';
import { shellBridgeTesting } from '../../../testing/shell-bridge.testing';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { ProfileComponent } from '../profile/profile.component';
import { SettingsComponent } from './settings.component';

const ROLES = {
  kc: 2,
  type: 'roles',
  self: 'write',
  roles: [
    { role: 'listen', name: 'Auditus', state: 'answers', handover: true },
    { role: 'write', name: 'Dictor', state: 'answers', handover: true },
    { role: 'conduct', name: 'Ratio', state: 'answers', handover: true },
  ],
};

describe('outline of settings and profile inside the client', () => {
  let shell: FakeShell;

  beforeEach(() => {
    shell = fakeShell(2, true, true);
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: ActivatedRoute, useValue: { fragment: new BehaviorSubject<string | null>(null) } },
        provideCogiArtCommon({
          storagePrefix: DICTOR_STORAGE_PREFIX,
          appName: DICTOR_APP_NAME,
          supportedLanguages: CORE_LANGUAGES,
          notifier: { error: vi.fn() },
        }),
        englishTranslation(),
        shellBridgeTesting(() => shell),
      ],
    });
    useEnglish();
  });

  afterEach(() => TestBed.resetTestingModule());

  const pages: readonly [string, Type<unknown>][] = [
    ['settings', SettingsComponent],
    ['profile', ProfileComponent],
  ];

  it.each(pages)('shows Dictor in full and the other apps as one row each on the %s page', (_name, page) => {
    const fixture = TestBed.createComponent(page);
    fixture.detectChanges();
    TestBed.inject(KcShellBridgeService).start();
    shell.post(ROLES);
    fixture.detectChanges();
    const host = fixture.nativeElement as HTMLElement;

    const blocks = [...host.querySelectorAll('.kc-sections-block, .kc-sections-row')].map((block) => block.id);
    const rows = [...host.querySelectorAll('.kc-sections-row .kc-sections-name')].map((row) => row.textContent?.trim());

    expect(blocks).toEqual(['kc-section-all', 'kc-section-listen', 'kc-section-write', 'kc-section-conduct']);
    expect(rows).toEqual(['Auditus', 'Ratio']);
  });
});
