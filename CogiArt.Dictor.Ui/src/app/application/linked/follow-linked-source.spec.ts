// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { KcLinkedPictureService, KcLinkedWatchService } from '@cogiart/common/app-link';
import { SessionState } from '../../domain/models/session/session-state.type';
import { SessionService } from '../session/session.service';
import { followLinkedSourceOnSignIn } from './follow-linked-source';

describe('following the linked app', () => {
  const state = signal<SessionState | null>(null);
  const watch = { start: vi.fn() };
  const picture = { load: vi.fn() };

  const follow = (): void => {
    TestBed.runInInjectionContext(() => followLinkedSourceOnSignIn());
    TestBed.tick();
  };

  beforeEach(() => {
    vi.clearAllMocks();
    state.set('SignedOut');
    TestBed.configureTestingModule({
      providers: [
        { provide: SessionService, useValue: { state } },
        { provide: KcLinkedWatchService, useValue: watch },
        { provide: KcLinkedPictureService, useValue: picture },
      ],
    });
  });

  it('asks nothing before the sign-in', () => {
    follow();

    expect(watch.start).not.toHaveBeenCalled();
    expect(picture.load).not.toHaveBeenCalled();
  });

  it('starts after the sign-in', () => {
    follow();

    state.set('SignedIn');
    TestBed.tick();

    expect(watch.start).toHaveBeenCalled();
    expect(picture.load).toHaveBeenCalled();
  });
});
