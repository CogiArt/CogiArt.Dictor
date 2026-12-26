// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { KcKeepPageService } from '@cogiart/common/core';
import { DOCUMENT } from '@angular/common';
import { TestBed } from '@angular/core/testing';
import { KC_SHELL_MARKER } from '@cogiart/common/core/shell/kc-shell.constants';
import { ShellSignalService } from './shell-signal.service';

describe('ShellSignalService', () => {
  let assign: ReturnType<typeof vi.fn>;
  let search: string;
  let marked: boolean;
  let hosted: boolean;

  const service = (): ShellSignalService => {
    const view: Record<string, unknown> = { location: { assign, get search() { return search; } } };
    if (marked) view['__DICTOR_SHELL__'] = true;
    if (hosted) view[KC_SHELL_MARKER] = Object.freeze({ contract: 1 });
    const fakeDocument = { defaultView: view };
    TestBed.configureTestingModule({ providers: [{ provide: DOCUMENT, useValue: fakeDocument }] });
    return TestBed.inject(ShellSignalService);
  };

  beforeEach(() => {
    assign = vi.fn();
    search = '';
    marked = false;
    hosted = false;
  });

  it('keeps the page for a shell signal, so unsaved input is not asked about', () => {
    search = '?shell=1';
    service().close();

    expect(TestBed.inject(KcKeepPageService).consume()).toBe(true);
  });

  it('signals the reserved paths the shell mirrors', () => {
    search = '?shell=1';
    const signals = service();

    signals.close();
    signals.login();
    signals.toggleAnswer();
    signals.openSettings();
    signals.sent('0b6e11aa-22bb-43cc-84dd-55ee66ff7788');

    expect(assign.mock.calls.map((call) => call[0])).toEqual([
      '/bar/__close',
      '/bar/__login',
      '/bar/__toggle-answer',
      '/bar/__settings',
      '/bar/__sent?orderId=0b6e11aa-22bb-43cc-84dd-55ee66ff7788',
    ]);
  });

  it('names no order in the one bar of a frame', () => {
    const view = { location: { assign, search: '?shell=1' }, [KC_SHELL_MARKER]: Object.freeze({ contract: 2, frame: true, oneBar: true }) };
    TestBed.configureTestingModule({ providers: [{ provide: DOCUMENT, useValue: { defaultView: view } }] });

    TestBed.inject(ShellSignalService).sent('0b6e11aa-22bb-43cc-84dd-55ee66ff7788');

    expect(assign.mock.calls.map((call) => call[0])).toEqual(['/bar/__sent']);
  });

  it('sends Escape of the bar as its own signal, so the shell can hide the chat panel first', () => {
    search = '?shell=1';
    service().escape();

    expect(assign).toHaveBeenCalledWith('/bar/__escape');
  });

  it('signals the chat panel paths only inside a shell window', () => {
    marked = true;
    const signals = service();

    signals.closePanel();
    signals.openOrderInWindow('0b6e11aa-22bb-43cc-84dd-55ee66ff7788');

    expect(assign.mock.calls.map((call) => call[0])).toEqual([
      '/panel/__close',
      '/panel/__open?orderId=0b6e11aa-22bb-43cc-84dd-55ee66ff7788',
    ]);
  });

  it('never leaves the chat panel page in a plain browser', () => {
    const signals = service();

    signals.closePanel();
    signals.openOrderInWindow('0b6e11aa-22bb-43cc-84dd-55ee66ff7788');

    expect(assign).not.toHaveBeenCalled();
  });

  it('reports ready and asks for a drag only when the shell loaded the page', () => {
    search = '?shell=1';
    const signals = service();
    signals.readyIfInShell();
    signals.dragIfInShell();

    expect(assign.mock.calls.map((call) => call[0])).toEqual(['/bar/__ready?contract=1', '/bar/__drag']);
  });

  it('stays on the page in a plain browser', () => {
    search = '';
    const signals = service();
    signals.readyIfInShell();
    signals.dragIfInShell();

    expect(assign).not.toHaveBeenCalled();
  });

  it.each([
    ['the client shell marker', () => (hosted = true)],
    ['the marker of the former Dictor shell', () => (marked = true)],
    ['the query of the shell', () => (search = '?shell=1')],
  ])('reports ready, asks for a drag and signals the bar paths with %s', (_name, mark) => {
    mark();
    const signals = service();

    signals.readyIfInShell();
    signals.dragIfInShell();
    signals.close();

    expect(assign.mock.calls.map((call) => call[0])).toEqual(['/bar/__ready?contract=1', '/bar/__drag', '/bar/__close']);
  });

  it('knows the client shell marker as a shell window', () => {
    hosted = true;

    expect(service().inShellWindow()).toBe(true);
  });

  it('sends no bar signal from a plain browser, so the bar page stays', () => {
    const signals = service();

    signals.close();
    signals.escape();
    signals.toggleAnswer();
    signals.sent('0b6e11aa-22bb-43cc-84dd-55ee66ff7788');

    expect(assign).not.toHaveBeenCalled();
  });

  it('opens the real sign-in and settings pages from a plain browser', () => {
    const signals = service();

    signals.login();
    signals.openSettings();

    expect(assign.mock.calls.map((call) => call[0])).toEqual(['/login', '/settings']);
  });

  it('asks a shell window to open the Windows microphone privacy settings', () => {
    marked = true;
    const signals = service();

    expect(signals.inShellWindow()).toBe(true);
    signals.openMicPrivacy();

    expect(assign.mock.calls.map((call) => call[0])).toEqual(['/__shell/mic-privacy']);
  });

  it('never leaves the page for the microphone settings in a plain browser', () => {
    const signals = service();

    expect(signals.inShellWindow()).toBe(false);
    signals.openMicPrivacy();

    expect(assign).not.toHaveBeenCalled();
  });
});
