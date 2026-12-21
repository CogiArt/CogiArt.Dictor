// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Page service of the input bar and the chat panel for their signals to the desktop shell: a real navigation of the page to a reserved same-origin path, which the shell
 * cancels and turns into an action (a router navigation would stay inside the page and never reach the shell). The ready and the drag
 * signal are sent only when the page was loaded by the shell (query shell=1), so the bar still works on its own in a browser.
 * inShellWindow tells whether the page runs in any shell window (bar or answer window, marked by the shell); openMicPrivacy asks the
 * shell to open the Windows privacy settings of the microphone and does nothing outside the shell. The chat panel's two signals (hide the
 * panel, open an order's full draft page in the text window) are sent only inside a shell window (marked by the shell), because in a plain
 * browser the navigation would leave the page.
 */
import { DOCUMENT } from '@angular/common';
import { inject, Injectable } from '@angular/core';
import {
  BAR_CLOSE_URL,
  BAR_DRAG_URL,
  BAR_ESCAPE_URL,
  BAR_LOGIN_URL,
  BAR_ORDER_PARAMETER,
  BAR_READY_URL,
  BAR_SENT_URL,
  BAR_SETTINGS_URL,
  BAR_SHELL_PARAMETER,
  BAR_SHELL_VALUE,
  BAR_TOGGLE_ANSWER_URL,
} from '../../domain/constants/bar-signal.constants';
import { PANEL_CLOSE_URL, PANEL_OPEN_URL } from '../../domain/constants/panel-signal.constants';
import { SHELL_MIC_PRIVACY_URL } from '../../domain/constants/shell-signal.constants';
import { isShellWindow } from '../../domain/helpers/shell-window.helper';

@Injectable({ providedIn: 'root' })
export class ShellSignalService {
  private readonly document = inject(DOCUMENT);

  close(): void {
    this.navigate(BAR_CLOSE_URL);
  }

  escape(): void {
    this.navigate(BAR_ESCAPE_URL);
  }

  closePanel(): void {
    if (this.inShellWindow()) this.navigate(PANEL_CLOSE_URL);
  }

  openOrderInWindow(orderId: string): void {
    const query = new URLSearchParams({ [BAR_ORDER_PARAMETER]: orderId });
    if (this.inShellWindow()) this.navigate(`${PANEL_OPEN_URL}?${query.toString()}`);
  }

  sent(orderId: string): void {
    const query = new URLSearchParams({ [BAR_ORDER_PARAMETER]: orderId });
    this.navigate(`${BAR_SENT_URL}?${query.toString()}`);
  }

  login(): void {
    this.navigate(BAR_LOGIN_URL);
  }

  toggleAnswer(): void {
    this.navigate(BAR_TOGGLE_ANSWER_URL);
  }

  openSettings(): void {
    this.navigate(BAR_SETTINGS_URL);
  }

  readyIfInShell(): void {
    if (this.inShell()) this.navigate(BAR_READY_URL);
  }

  dragIfInShell(): void {
    if (this.inShell()) this.navigate(BAR_DRAG_URL);
  }

  inShellWindow(): boolean {
    return isShellWindow(this.document.defaultView);
  }

  openMicPrivacy(): void {
    if (this.inShellWindow()) this.navigate(SHELL_MIC_PRIVACY_URL);
  }

  private inShell(): boolean {
    const search = this.document.defaultView?.location.search ?? '';
    return new URLSearchParams(search).get(BAR_SHELL_PARAMETER) === BAR_SHELL_VALUE;
  }

  private navigate(url: string): void {
    this.document.defaultView?.location.assign(url);
  }
}
