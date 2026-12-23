// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Inside the client shell, theme and language are one choice for all apps: the main window (through the section jumps of the
 * library), the input bar and the chat panel of Dictor show what the shell posts, without any wiring of Dictor's own.
 */
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { KcPanelFrameComponent } from '@cogiart/common/bar';
import { KcSectionJumpService } from '@cogiart/common/frame';
import { LanguageService } from '@cogiart/common/language';
import { FakeShell, fakeShell } from '@cogiart/common/testing/fake-shell.testing';
import { ThemeService } from '@cogiart/common/theme';
import { shellBridgeTesting } from './testing/shell-bridge.testing';
import { speechTesting } from './testing/speech.testing';
import { englishTranslation } from './testing/translation.testing';

describe('theme and language from the client shell', () => {
  let shell: FakeShell;

  beforeEach(() => {
    localStorage.clear();
    shell = fakeShell(2, true, true, true);
    TestBed.configureTestingModule({
      providers: [provideRouter([]), englishTranslation(), ...speechTesting(), shellBridgeTesting(() => shell)],
    });
  });

  afterEach(() => TestBed.resetTestingModule());

  const shown = (): void => {
    shell.post({ kc: 2, type: 'appearance', theme: 'dark', language: 'fr' });

    expect(TestBed.inject(ThemeService).theme()).toBe('dark');
    expect(TestBed.inject(LanguageService).language()).toBe('fr');
  };

  it('is shown by the main window', () => {
    TestBed.inject(KcSectionJumpService).start();
    shown();
  });

  it('is shown by the chat panel', () => {
    TestBed.createComponent(KcPanelFrameComponent).componentRef.setInput('role', 'write');
    shown();
  });
});
