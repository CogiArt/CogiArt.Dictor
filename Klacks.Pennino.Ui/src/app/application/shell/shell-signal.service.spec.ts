// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { DOCUMENT } from '@angular/common';
import { TestBed } from '@angular/core/testing';
import { ShellSignalService } from './shell-signal.service';

describe('ShellSignalService', () => {
  let assign: ReturnType<typeof vi.fn>;
  let search: string;

  const service = (): ShellSignalService => {
    const fakeDocument = { defaultView: { location: { assign, get search() { return search; } } } };
    TestBed.configureTestingModule({ providers: [{ provide: DOCUMENT, useValue: fakeDocument }] });
    return TestBed.inject(ShellSignalService);
  };

  beforeEach(() => {
    assign = vi.fn();
    search = '';
  });

  it('signals the reserved paths the shell mirrors', () => {
    const signals = service();

    signals.close();
    signals.login();
    signals.toggleAnswer();
    signals.sent('0b6e11aa-22bb-43cc-84dd-55ee66ff7788');

    expect(assign.mock.calls.map((call) => call[0])).toEqual([
      '/bar/__close',
      '/bar/__login',
      '/bar/__toggle-answer',
      '/bar/__sent?orderId=0b6e11aa-22bb-43cc-84dd-55ee66ff7788',
    ]);
  });

  it('reports ready and asks for a drag only when the shell loaded the page', () => {
    search = '?shell=1';
    const signals = service();
    signals.readyIfInShell();
    signals.dragIfInShell();

    expect(assign.mock.calls.map((call) => call[0])).toEqual(['/bar/__ready', '/bar/__drag']);
  });

  it('stays on the page in a plain browser', () => {
    search = '';
    const signals = service();
    signals.readyIfInShell();
    signals.dragIfInShell();

    expect(assign).not.toHaveBeenCalled();
  });
});
