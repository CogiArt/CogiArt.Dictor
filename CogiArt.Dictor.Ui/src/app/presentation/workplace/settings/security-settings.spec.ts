// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { KcLinkedSignInService } from '@cogiart/common/auth';
import { SessionService } from '../../../application/session/session.service';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { SignInOriginComponent } from './sign-in-origin.component';

describe('SignInOriginComponent', () => {
  const throughSource = signal(false);
  const throughEmergencyLink = signal(false);
  let takesPart: boolean;
  let name: string | null;

  const line = (): string | null => {
    const fixture = TestBed.createComponent(SignInOriginComponent);
    fixture.detectChanges();
    return (fixture.nativeElement as HTMLElement).textContent?.trim() || null;
  };

  beforeEach(() => {
    throughSource.set(false);
    throughEmergencyLink.set(false);
    takesPart = true;
    name = 'My Source';
    TestBed.configureTestingModule({
      providers: [
        englishTranslation(),
        { provide: SessionService, useValue: { throughSource, throughEmergencyLink } },
        { provide: KcLinkedSignInService, useValue: { takesPart: () => takesPart, sourceName: () => name } },
      ],
    });
    useEnglish();
  });

  it('names the app the session came from', () => {
    throughSource.set(true);

    expect(line()).toBe('Signed in through My Source.');
  });

  it('says so without a name when the link gives none', () => {
    throughSource.set(true);
    name = null;

    expect(line()).toBe('Signed in through the connected app.');
  });

  it('says that the own password opened the session', () => {
    expect(line()).toBe('Signed in with your own password.');
  });

  it('names the emergency link that opened the session, never an own password', () => {
    throughEmergencyLink.set(true);

    expect(line()).toBe('Signed in with an emergency link.');
  });

  it('says nothing in a plain browser', () => {
    takesPart = false;

    expect(line()).toBeNull();
  });
});
