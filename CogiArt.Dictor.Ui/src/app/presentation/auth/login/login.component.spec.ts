// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { KcLinkedSignInService, KcSignInPhase, KcSignInPhaseName } from '@cogiart/common/auth';
import { KcSectionJumpService } from '@cogiart/common/frame';
import { of } from 'rxjs';
import { SessionService } from '../../../application/session/session.service';
import { SessionState } from '../../../domain/models/session/session-state.type';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { LoginComponent } from './login.component';

describe('LoginComponent with the shared sign-in', () => {
  let fixture: ComponentFixture<LoginComponent>;
  let takesPart: boolean;
  const state = signal<SessionState | null>('SignedOut');
  const phase = signal<KcSignInPhaseName>(KcSignInPhase.IDLE);
  const session = {
    state,
    checkFailed: signal(false),
    passwordMaxLength: signal(128),
    secondFactorRequired: signal(false),
    login: vi.fn(() => of(undefined)),
    refresh: vi.fn(() => of('SignedIn')),
  };
  const linked = {
    takesPart: () => takesPart,
    phase,
    sourceName: () => 'Auditus',
    open: vi.fn(() => Promise.resolve(false)),
    signIn: vi.fn(() => Promise.resolve(false)),
    signedIn: vi.fn(),
  };
  const jumps = { start: vi.fn() };

  const query = <T extends HTMLElement = HTMLElement>(selector: string): T | null => (fixture.nativeElement as HTMLElement).querySelector<T>(selector);

  const create = async (): Promise<void> => {
    fixture = TestBed.createComponent(LoginComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  beforeEach(() => {
    vi.clearAllMocks();
    takesPart = true;
    state.set('SignedOut');
    phase.set(KcSignInPhase.OPENING);
    TestBed.configureTestingModule({
      imports: [LoginComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        englishTranslation(),
        { provide: SessionService, useValue: session },
        { provide: KcLinkedSignInService, useValue: linked },
        { provide: KcSectionJumpService, useValue: jumps },
      ],
    });
    useEnglish();
  });

  it('shows no password form while the source is asked', async () => {
    await create();

    expect(linked.open).toHaveBeenCalled();
    expect(query('#login-password')).toBeNull();
    expect(jumps.start).toHaveBeenCalled();
  });

  it('keeps the own password as the way out when the source cannot be reached', async () => {
    phase.set(KcSignInPhase.SOURCE_UNREACHABLE);

    await create();

    expect(query('#login-password')).not.toBeNull();
    expect(query('.emergency-title, .status')).not.toBeNull();
  });

  it('opens the wanted page once the source signed it in', async () => {
    await create();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    phase.set(KcSignInPhase.SIGNED_IN);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(session.refresh).toHaveBeenCalled();
    expect(navigate).toHaveBeenCalledWith('/drafts');
  });

  it('is the form of today in a plain browser', async () => {
    takesPart = false;

    await create();

    expect(query('#login-password')).not.toBeNull();
    expect(query('kc-linked-sign-in')).toBeNull();
    expect(linked.open).not.toHaveBeenCalled();
    expect(jumps.start).not.toHaveBeenCalled();
  });
});
