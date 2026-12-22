// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { KC_SHELL_MARKER } from '@cogiart/common/core/shell/kc-shell.constants';
import { shellMicPermissionReset } from './shell-mic-permission-reset';

describe('shellMicPermissionReset', () => {
  it('is offered only in a shell window and sends the reserved reset path there', async () => {
    const assign = vi.fn();
    const shell = { __DICTOR_SHELL__: true, location: { assign } } as unknown as Window;
    const browser = { location: { assign } } as unknown as Window;

    const reset = shellMicPermissionReset(shell);
    await reset?.();

    expect(shellMicPermissionReset(browser)).toBeUndefined();
    expect(shellMicPermissionReset(null)).toBeUndefined();
    expect(assign.mock.calls.map((call) => call[0])).toEqual(['/__shell/mic-reset']);
  });

  it('is offered in a window of the client shell', () => {
    const view = { [KC_SHELL_MARKER]: { contract: 1 }, location: { assign: vi.fn() } } as unknown as Window;

    expect(shellMicPermissionReset(view)).toBeDefined();
  });
});
