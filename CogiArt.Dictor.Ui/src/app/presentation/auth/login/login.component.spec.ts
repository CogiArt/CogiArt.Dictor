// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { KcLinkedSignInService, KcSignInPhase, KcSignInPhaseName } from '@cogiart/common/auth';
import { KcShellBridgeService, KcShellHostService } from '@cogiart/common/core';
import { of, Subject } from 'rxjs';
import { SessionService } from '../../../application/session/session.service';
import { SessionState } from '../../../domain/models/session/session-state.type';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { LoginComponent } from './login.component';

describe('LoginComponent with the shared sign-in', () => {
  let fixture: ComponentFixture<LoginComponent>;
  let takesPart: boolean;
  const state = signal<SessionState | null>('SignedOut');
  const phase = signal<KcSignInPhaseName>(KcSignInPhase.IDLE);
  const signInAtHouse = signal(false);
  const session = {
    state,
    checkFailed: signal(false),
    passwordMaxLength: signal(128),
    secondFactorRequired: signal(false),
    signInAtHouse,
    login: vi.fn(() => of(undefined)),
    refresh: vi.fn(() => of('SignedIn')),
  };
  let connection: string | null = 'My Source';
  const linked = {
    takesPart: () => takesPart,
    sourceName: () => 'My Source',
    tooMany: () => false,
    connection: () => connection,
    loadSource: vi.fn(),
    useOwnPassword: vi.fn(),
    phase,
    open: vi.fn(() => Promise.resolve(false)),
    signIn: vi.fn(() => Promise.resolve(false)),
    signedIn: vi.fn(),
  };
  let hosted: boolean;
  let passesSignIn: boolean;
  let shellSays: (message: { type: string }) => void;
  const bridge = {
    passesSignIn: () => passesSignIn,
    onMessage: (listener: (message: { type: string }) => void) => {
      shellSays = listener;
      return () => undefined;
    },
  };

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
    signInAtHouse.set(false);
    hosted = false;
    passesSignIn = false;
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
        { provide: KcShellBridgeService, useValue: bridge },
        { provide: KcShellHostService, useValue: { isHosted: () => hosted } },
      ],
    });
    useEnglish();
  });

  it('shows no password form while the source is asked', async () => {
    await create();

    expect(linked.open).toHaveBeenCalled();
    expect(query('#login-password')).toBeNull();
  });

  it('keeps the own password as the way out when the source cannot be reached', async () => {
    phase.set(KcSignInPhase.SOURCE_UNREACHABLE);

    await create();

    expect(query('#login-password')).not.toBeNull();
    expect(query('.emergency-title, .status')).not.toBeNull();
  });

  it('says that the source can not be used', async () => {
    phase.set(KcSignInPhase.OWN_SIGN_IN);

    await create();

    expect(query('.source-hint')?.textContent).toContain('My Source');
  });

  it('says nothing about a source after the own choice or without a link', async () => {
    phase.set(KcSignInPhase.OWN_CHOSEN);
    await create();
    expect(query('.source-hint')).toBeNull();
    expect(query('#login-password')).not.toBeNull();

    connection = null;
    phase.set(KcSignInPhase.OWN_SIGN_IN);
    await create();
    expect(query('.source-hint')).toBeNull();
    connection = 'My Source';
  });

  it('drops a running password sign-in when the shell signs out', async () => {
    takesPart = false;
    const answer = new Subject<undefined>();
    session.login.mockReturnValueOnce(answer);
    await create();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    fixture.componentInstance.password.set('secret');
    fixture.componentInstance.submit(new Event('submit'));

    shellSays({ type: 'signed-out' });
    answer.next(undefined);

    expect(answer.observed).toBe(false);
    expect(navigate).not.toHaveBeenCalled();
    expect(fixture.componentInstance.busy()).toBe(false);
  });

  it('opens the wanted page once the source signed it in', async () => {
    await create();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    phase.set(KcSignInPhase.SIGNED_IN);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(session.refresh).toHaveBeenCalled();
    expect(navigate).toHaveBeenCalledWith('/overview');
  });

  it('leads back to the confirmation the sign-in was asked for', async () => {
    takesPart = false;
    const back = '/modal/confirm?ref=run-1&back=1';
    await create();
    fixture.componentRef.setInput('returnUrl', back);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    fixture.componentInstance.password.set('secret');
    fixture.componentInstance.submit(new Event('submit'));

    expect(navigate).toHaveBeenCalledWith(back);
  });

  it('is the form of today in a plain browser', async () => {
    takesPart = false;

    await create();

    expect(query('#login-password')).not.toBeNull();
    expect(query('kc-linked-sign-in')).toBeNull();
    expect(linked.open).not.toHaveBeenCalled();
  });

  describe('where the owner signs in at the house', () => {
    beforeEach(() => {
      signInAtHouse.set(true);
      takesPart = false;
    });

    it('leads there by a button in a plain browser and asks for no password', async () => {
      await create();

      expect(query('#kc-house-sign-in')).not.toBeNull();
      expect(query('input')).toBeNull();
      expect(query('.forgot-hint')).toBeNull();
    });

    it.each([
      [true, 'auth.sign-in.at-house'],
      [false, 'auth.house.update-client'],
    ])('inside a shell shows a text and neither form nor button (passes the sign-in: %s)', async (passes, text) => {
      hosted = true;
      passesSignIn = passes;

      await create();

      expect(query('#login-at-house p')?.textContent).toContain(text);
      expect(query('input, #kc-house-sign-in')).toBeNull();
    });
  });
});
