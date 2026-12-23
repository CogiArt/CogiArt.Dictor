// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { KcShellSignOutHost, KcShellSignOutService } from '@cogiart/common/auth';
import { of } from 'rxjs';
import { DataSessionService } from '../../infrastructure/api/data-session.service';
import { SessionState } from '../../domain/models/session/session-state.type';
import { SessionService } from './session.service';
import { ShellSignOutHostService } from './shell-sign-out-host.service';

describe('ShellSignOutHostService', () => {
  const state = signal<SessionState | null>('SignedIn');
  const session = { state, markSignedOut: vi.fn(() => state.set('SignedOut')) };
  const api = { logout: vi.fn(() => of(undefined)) };
  const router = { url: '/drafts', currentNavigation: () => null, navigate: vi.fn(() => Promise.resolve(true)), serializeUrl: () => '' };
  let host: KcShellSignOutHost;

  beforeEach(() => {
    vi.clearAllMocks();
    state.set('SignedIn');
    router.url = '/drafts';
    TestBed.configureTestingModule({
      providers: [
        { provide: SessionService, useValue: session },
        { provide: DataSessionService, useValue: api },
        { provide: Router, useValue: router },
        { provide: KcShellSignOutService, useValue: { start: (given: KcShellSignOutHost) => (host = given), holding: () => false } },
      ],
    });
    TestBed.inject(ShellSignOutHostService).start();
  });

  it('ends the session at the server and leaves a failure to the library', () => {
    host.endSession().subscribe();

    expect(api.logout).toHaveBeenCalled();
    expect(session.markSignedOut).not.toHaveBeenCalled();
  });

  it('shows a page as signed out on the sign-in page', () => {
    host.showSignedOut();

    expect(state()).toBe('SignedOut');
    expect(router.navigate).toHaveBeenCalledWith(['/login']);
  });

  it('keeps the bar where it is', () => {
    router.url = '/bar?shell=1';

    host.showSignedOut();

    expect(state()).toBe('SignedOut');
    expect(router.navigate).not.toHaveBeenCalled();
  });
});
