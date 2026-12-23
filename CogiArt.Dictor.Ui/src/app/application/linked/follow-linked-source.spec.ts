// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { DataAppLinkService, KcLinkedPictureService, KcLinkedWatchService } from '@cogiart/common/app-link';
import { of } from 'rxjs';
import { SessionState } from '../../domain/models/session/session-state.type';
import { SessionService } from '../session/session.service';
import { followLinkedSourceOnSignIn } from './follow-linked-source';
import { SourceNameService } from './source-name.service';

describe('following the linked app', () => {
  const state = signal<SessionState | null>(null);
  const watch = { start: vi.fn() };
  const picture = { load: vi.fn() };
  let sourceName: string | null;
  const link = { status: vi.fn(() => of({ sourceName })) };

  const follow = (): void => {
    TestBed.runInInjectionContext(() => followLinkedSourceOnSignIn());
    TestBed.tick();
  };

  beforeEach(() => {
    vi.clearAllMocks();
    state.set('SignedOut');
    sourceName = 'My Source';
    TestBed.configureTestingModule({
      providers: [
        { provide: SessionService, useValue: { state } },
        { provide: KcLinkedWatchService, useValue: watch },
        { provide: KcLinkedPictureService, useValue: picture },
        { provide: DataAppLinkService, useValue: link },
      ],
    });
  });

  it('asks nothing before the sign-in', () => {
    follow();

    expect(watch.start).not.toHaveBeenCalled();
    expect(link.status).not.toHaveBeenCalled();
  });

  it('starts after the sign-in and keeps the name of the link', () => {
    follow();

    state.set('SignedIn');
    TestBed.tick();

    expect(watch.start).toHaveBeenCalled();
    expect(picture.load).toHaveBeenCalled();
    expect(TestBed.inject(SourceNameService).name()).toBe('My Source');
  });

  it('forgets the name once there is no link any more', () => {
    follow();
    state.set('SignedIn');
    TestBed.tick();
    state.set('SignedOut');
    TestBed.tick();
    sourceName = null;

    state.set('SignedIn');
    TestBed.tick();

    expect(TestBed.inject(SourceNameService).name()).toBe('');
  });
});
