// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { SessionService } from '../../../application/session/session.service';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { HelpComponent } from './help.component';

describe('HelpComponent', () => {
  const serverMode = signal(false);

  const page = (): string => {
    const fixture = TestBed.createComponent(HelpComponent);
    fixture.detectChanges();
    return (fixture.nativeElement as HTMLElement).textContent ?? '';
  };

  beforeEach(() => {
    serverMode.set(false);
    TestBed.configureTestingModule({
      providers: [englishTranslation(), { provide: SessionService, useValue: { serverMode } }],
    });
    useEnglish();
  });

  it('says on this computer why cloud assistants cannot connect', () => {
    expect(page()).toContain('because Dictor runs only on this computer');
  });

  it('says on a server that OAuth is missing', () => {
    serverMode.set(true);

    const text = page();

    expect(text).toContain('Dictor offers no sign-in by OAuth.');
    expect(text).not.toContain('runs only on this computer');
  });

  it('says on a server that other apps cannot hand over text', () => {
    serverMode.set(true);

    const text = page();

    expect(text).toContain('Only a Dictor running on your own computer');
    expect(text).not.toContain('proven to come from this computer');
  });
});
