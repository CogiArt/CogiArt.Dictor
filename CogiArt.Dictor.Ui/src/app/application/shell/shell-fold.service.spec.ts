// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { DOCUMENT } from '@angular/common';
import { TestBed } from '@angular/core/testing';
import { ShellFoldService } from './shell-fold.service';

describe('ShellFoldService', () => {
  let visibility: DocumentVisibilityState;

  const open = (marker: object | undefined) => {
    const webview = new EventTarget();
    const view = { __KC_SHELL__: marker, chrome: { webview } };
    const document = Object.defineProperty(Object.assign(new EventTarget(), { defaultView: view }), 'visibilityState', {
      get: () => visibility,
    });
    TestBed.configureTestingModule({ providers: [{ provide: DOCUMENT, useValue: document }] });
    const folded = vi.fn();
    const subscription = TestBed.inject(ShellFoldService).folded$.subscribe(folded);
    const post = (data: unknown): void => {
      webview.dispatchEvent(new MessageEvent('message', { data }));
    };
    const hide = (): void => {
      visibility = 'hidden';
      document.dispatchEvent(new Event('visibilitychange'));
    };
    return { folded, post, hide, subscription };
  };

  beforeEach(() => (visibility = 'visible'));
  afterEach(() => TestBed.resetTestingModule());

  it('tells of the folded message and of the page becoming hidden', () => {
    const shell = open({ contract: 2, keepsOnFold: true });

    shell.post({ kc: 2, type: 'folded' });
    shell.hide();

    expect(shell.folded).toHaveBeenCalledTimes(2);
  });

  it('ignores other messages and stops listening with the subscription', () => {
    const shell = open({ contract: 2, keepsOnFold: true });

    shell.post({ kc: 2, type: 'roles' });
    shell.post({ kc: 1, type: 'folded' });
    shell.post('folded');
    shell.post(null);
    shell.subscription.unsubscribe();
    shell.post({ kc: 2, type: 'folded' });

    expect(shell.folded).not.toHaveBeenCalled();
  });

  it.each([
    ['an older shell', { contract: 1 }],
    ['a shell that loads the bar again', { contract: 2 }],
    ['a plain browser', undefined],
  ])('says nothing in %s', (_case, marker) => {
    const shell = open(marker);

    shell.post({ kc: 2, type: 'folded' });
    shell.hide();

    expect(shell.folded).not.toHaveBeenCalled();
  });
});
