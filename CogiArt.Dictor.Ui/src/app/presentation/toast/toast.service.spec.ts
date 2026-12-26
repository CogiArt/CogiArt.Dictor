// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { KcToastService } from '@cogiart/common/frame';
import { SessionService } from '../../application/session/session.service';
import { ToastService } from './toast.service';

describe('ToastService', () => {
  let service: ToastService;
  const shown = () => service.toasts().map((toast) => [toast.kind, toast.textOrTpl]);

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(ToastService);
  });

  it('shows a confirmation as a message and an error as an alarm', () => {
    service.showSuccess('Gespeichert.');
    service.showError('Failed');

    expect(shown()).toEqual([
      ['message', 'Gespeichert.'],
      ['alarm', 'Failed'],
    ]);
  });

  it('shows a confirmation with a button that keeps the newest action', () => {
    const first = vi.fn();
    const second = vi.fn();

    service.showAction('Erledigt.', 'Rückgängig', first);
    service.showAction('Erledigt.', 'Rückgängig', second);
    const toasts = TestBed.inject(KcToastService).toasts();
    toasts[0].action?.run();

    expect(toasts.length).toBe(1);
    expect([first.mock.calls.length, second.mock.calls.length]).toEqual([0, 1]);
  });

  it('empties the list when the session becomes signed out, because a toast can carry a letter subject', () => {
    const session = TestBed.inject(SessionService);
    session.state.set('SignedIn');
    service.showSuccess('A');
    TestBed.tick();

    session.markSignedOut();
    TestBed.tick();

    expect(service.toasts()).toEqual([]);
  });
});
