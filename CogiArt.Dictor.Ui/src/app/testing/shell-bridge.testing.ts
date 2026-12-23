// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The real shell bridge of CogiArt.Common on the window of a fake client shell, for specs that need the messages of the shell.
 */
import { DOCUMENT } from '@angular/common';
import { Injector, Provider } from '@angular/core';
import { KcKeepPageService, KcShellBridgeService } from '@cogiart/common/core';
import { FakeShell } from '@cogiart/common/testing/fake-shell.testing';

export function shellBridgeTesting(shellWindow: () => FakeShell): Provider {
  return {
    provide: KcShellBridgeService,
    useFactory: () =>
      Injector.create({
        providers: [{ provide: DOCUMENT, useValue: { defaultView: shellWindow().view } }, { provide: KcShellBridgeService }, { provide: KcKeepPageService }],
      }).get(KcShellBridgeService),
  };
}
