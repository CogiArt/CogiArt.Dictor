// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { KcLinkedSignInService } from '@cogiart/common/auth';
import { KC_NOTIFIER, KcShellBridgeService, KcShellMessage, KcUnsavedInputService } from '@cogiart/common/core';
import { AppComponent } from './app.component';
import { SessionService } from './application/session/session.service';
import { ShellSignOutHostService } from './application/session/shell-sign-out-host.service';
import { SessionState } from './domain/models/session/session-state.type';

@Component({ template: '' })
class PageComponent {}

const ITEM = '0f1e2d3c-4b5a-6978-8796-a5b4c3d2e1f0';

describe('a jump from another app to an order', () => {
  const state = signal<SessionState | null>('SignedIn');
  const unsaved = signal<'input' | null>(null);
  const notified = vi.fn();
  let send: (message: KcShellMessage) => void;
  let router: Router;

  const open = async (): Promise<void> => {
    send({ type: 'open', page: 'item', section: null, item: ITEM });
    await new Promise((resolve) => setTimeout(resolve));
  };

  const start = async (): Promise<void> => {
    TestBed.createComponent(AppComponent);
    router = TestBed.inject(Router);
    await router.navigateByUrl('/drafts');
  };

  beforeEach(() => {
    state.set('SignedIn');
    unsaved.set(null);
    vi.clearAllMocks();
    const listeners: ((message: KcShellMessage) => void)[] = [];
    send = (message) => listeners.forEach((listener) => listener(message));
    const bridge = {
      onMessage: (listener: (message: KcShellMessage) => void) => listeners.push(listener),
      signal: vi.fn(),
      start: vi.fn(),
      opensItems: () => true,
      lastOpenPath: () => null,
      passesSignIn: () => false,
      available: () => true,
    };
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([
          { path: 'drafts', component: PageComponent },
          { path: 'orders/:id', component: PageComponent },
        ]),
        { provide: KcShellBridgeService, useValue: bridge },
        { provide: KcLinkedSignInService, useValue: { takesPart: () => false } },
        { provide: ShellSignOutHostService, useValue: { start: vi.fn() } },
        { provide: SessionService, useValue: { state } },
        { provide: KcUnsavedInputService, useValue: { state: () => unsaved() } },
        { provide: KC_NOTIFIER, useValue: { error: notified } },
      ],
    }).overrideComponent(AppComponent, { set: { template: '', imports: [] } });
  });

  afterEach(() => TestBed.resetTestingModule());

  it('opens the order page', async () => {
    await start();

    await open();

    expect(router.url).toBe(`/orders/${ITEM}`);
  });

  it('keeps the page with unsaved input and says so', async () => {
    await start();
    unsaved.set('input');

    await open();

    expect(router.url).toBe('/drafts');
    expect(notified).toHaveBeenCalledWith('frame.sections-unsaved');
  });

  it('shows the order after the sign-in when nobody was signed in', async () => {
    await start();
    state.set('SignedOut');
    await open();

    state.set('SignedIn');
    await router.navigateByUrl('/drafts?signed=in');
    await new Promise((resolve) => setTimeout(resolve));

    expect(router.url).toBe(`/orders/${ITEM}`);
  });
});
