// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * A sign-out in another app, end to end inside the page: the real sign-out of CogiArt.Common, Dictor's session services and
 * interceptors, and a stand-in client shell.
 */
import { DOCUMENT } from '@angular/common';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { documentWithShell, fakeShell } from '@cogiart/common/testing/fake-shell.testing';
import { dictorRequestInterceptor } from '../../infrastructure/http/dictor-request.interceptor';
import { SessionService } from './session.service';
import { ShellSignOutHostService } from './shell-sign-out-host.service';

describe('a sign-out in another app', () => {
  afterEach(() => vi.useRealTimers());

  it('gives up after five seconds when the server says nothing, and ends the session on a later try', async () => {
    vi.useFakeTimers();
    const shell = fakeShell(2, true, undefined, undefined, true);
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([dictorRequestInterceptor])),
        provideHttpClientTesting(),
        { provide: DOCUMENT, useValue: documentWithShell(shell) },
      ],
    });
    const http = TestBed.inject(HttpTestingController);
    const session = TestBed.inject(SessionService);
    session.state.set('SignedIn');
    TestBed.inject(ShellSignOutHostService).start();
    await vi.advanceTimersByTimeAsync(1000);

    shell.post({ kc: 2, type: 'signed-out', ref: '7' });
    await vi.advanceTimersByTimeAsync(10);
    http.expectOne('/api/session/logout');
    await vi.advanceTimersByTimeAsync(5000 + 2000);
    http.expectOne('/api/session/logout').flush(null, { status: 204, statusText: 'No Content' });
    await vi.advanceTimersByTimeAsync(1000);

    expect(shell.navigations).toContain('/__shell/signed-out?done=7');
    expect(session.state()).toBe('SignedOut');
  });

  it('ends the session at the server and confirms it to the shell', async () => {
    vi.useFakeTimers();
    const shell = fakeShell(2, true, undefined, undefined, true);
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([dictorRequestInterceptor])),
        provideHttpClientTesting(),
        { provide: DOCUMENT, useValue: documentWithShell(shell) },
      ],
    });
    const http = TestBed.inject(HttpTestingController);
    const session = TestBed.inject(SessionService);
    session.state.set('SignedIn');
    TestBed.inject(ShellSignOutHostService).start();
    await vi.advanceTimersByTimeAsync(1000);

    shell.post({ kc: 2, type: 'signed-out', ref: '7' });
    await vi.advanceTimersByTimeAsync(10);
    const logout = http.expectOne('/api/session/logout');
    expect(logout.request.headers.get('X-Dictor-Request')).toBe('1');
    logout.flush(null, { status: 204, statusText: 'No Content' });
    await vi.advanceTimersByTimeAsync(1000);

    expect(shell.navigations).toContain('/__shell/signed-out?done=7');
    expect(session.state()).toBe('SignedOut');
  });
});
