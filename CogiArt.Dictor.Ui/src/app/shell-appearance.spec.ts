// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Inside the client shell, theme and language are one choice for all apps: Dictor's main window shows what the shell posts,
 * without any wiring of Dictor's own (the input bar and the chat panel are covered in their own specs).
 */
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { LanguageService } from '@cogiart/common/language';
import { FakeShell, fakeShell } from '@cogiart/common/testing/fake-shell.testing';
import { ThemeService } from '@cogiart/common/theme';
import { OrderOverviewStore } from './application/orders/order-overview.store';
import { SessionService } from './application/session/session.service';
import { ShellComponent } from './presentation/surface/shell/shell.component';
import { ToastService } from './presentation/toast/toast.service';
import { shellBridgeTesting } from './testing/shell-bridge.testing';
import { speechTesting } from './testing/speech.testing';
import { englishTranslation } from './testing/translation.testing';

describe('theme and language from the client shell', () => {
  let shell: FakeShell;

  beforeEach(() => {
    localStorage.clear();
    shell = fakeShell(2, true, true, true);
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        englishTranslation(),
        ...speechTesting(),
        shellBridgeTesting(() => shell),
        { provide: SessionService, useValue: {} },
        { provide: ToastService, useValue: {} },
        { provide: OrderOverviewStore, useValue: { refresh: vi.fn(), orders: () => null, ordersErrorKey: () => null, filings: () => null } },
      ],
    });
  });

  afterEach(() => TestBed.resetTestingModule());

  const shown = (): void => {
    shell.post({ kc: 2, type: 'appearance', theme: 'dark', language: 'fr' });

    expect(TestBed.inject(ThemeService).theme()).toBe('dark');
    expect(TestBed.inject(LanguageService).language()).toBe('fr');
  };

  it('is shown by the main window of Dictor', () => {
    TestBed.createComponent(ShellComponent);
    shown();
  });
});
