// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { of } from 'rxjs';
import { KcLinkedSignInService, KcShellSignOutService } from '@cogiart/common/auth';
import { SessionState } from '../../domain/models/session/session-state.type';
import { SessionExpiryService } from './session-expiry.service';
import { SessionService } from './session.service';

describe('SessionExpiryService with the shared sign-in', () => {
  const state = signal<SessionState | null>('SignedIn');
  const holding = signal(false);
  let takesPart: boolean;
  let answer: boolean;
  const session = { state, markSignedOut: vi.fn(() => state.set('SignedOut')), refresh: vi.fn(() => of('SignedIn')) };
  const linked = { takesPart: () => takesPart, afterUnauthorized: vi.fn(() => Promise.resolve(answer)) };
  const router = {
    url: '/drafts',
    currentNavigation: () => null,
    navigate: vi.fn(() => Promise.resolve(true)),
    serializeUrl: () => '',
  };
  let expiry: SessionExpiryService;

  beforeEach(() => {
    vi.clearAllMocks();
    state.set('SignedIn');
    holding.set(false);
    takesPart = true;
    answer = true;
    router.url = '/drafts';
    TestBed.configureTestingModule({
      providers: [
        { provide: SessionService, useValue: session },
        { provide: KcLinkedSignInService, useValue: linked },
        { provide: KcShellSignOutService, useValue: { holding } },
        { provide: Router, useValue: router },
      ],
    });
    expiry = TestBed.inject(SessionExpiryService);
  });

  const settle = (): Promise<void> => new Promise((resolve) => setTimeout(resolve));

  it('tries the source once and keeps the page when a session exists again', async () => {
    expiry.end();
    expiry.end();
    await settle();

    expect(linked.afterUnauthorized).toHaveBeenCalledTimes(1);
    expect(session.refresh).toHaveBeenCalledTimes(1);
    expect(session.markSignedOut).not.toHaveBeenCalled();
    expect(router.navigate).not.toHaveBeenCalled();
  });

  it('opens the sign-in page when the source gives no session', async () => {
    answer = false;

    expiry.end();
    await settle();

    expect(state()).toBe('SignedOut');
    expect(router.navigate).toHaveBeenCalledTimes(1);
  });

  it('leaves a page with unsaved input alone after a sign-out', async () => {
    holding.set(true);

    expiry.end();
    await settle();

    expect(linked.afterUnauthorized).not.toHaveBeenCalled();
    expect(router.navigate).not.toHaveBeenCalled();
  });

  it.each(['/panel', '/modal/confirm?ref=draft-1'])('never asks from %s', async (url) => {
    router.url = url;

    expiry.end();
    await settle();

    expect(linked.afterUnauthorized).not.toHaveBeenCalled();
    expect(state()).toBe('SignedOut');
  });

  it('leaves the page the house comes back to where it is', () => {
    takesPart = false;
    router.url = '/from-house';

    expiry.end();
    expiry.openSignIn();

    expect(router.navigate).not.toHaveBeenCalled();
  });

  it('does as before without the shared sign-in', () => {
    takesPart = false;

    expiry.end();

    expect(state()).toBe('SignedOut');
    expect(router.navigate).toHaveBeenCalledTimes(1);
  });
});
