// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Page service of the input bar and the chat panel for their signals to the desktop shell: a real navigation of the page to a reserved
 * same-origin path, which the shell cancels and turns into an action (a router navigation would stay inside the page and never reach the
 * shell). The bar counts as hosted in a shell window (see isShellWindow) or when the shell loaded it with the query shell=1. Outside a
 * shell no signal is sent, so the bar keeps its page in a plain browser; only sign-in and settings open the real pages there.
 * inShellWindow tells whether the page runs in any shell window (bar or answer window); openMicPrivacy asks the shell to open the Windows
 * privacy settings of the microphone. The chat panel's two signals (hide the panel, open an order's full draft page in the text window)
 * are sent only inside a shell window.
 */
import { KcKeepPageService, kcShellShowsOneBar } from '@cogiart/common/core';
import { DOCUMENT } from '@angular/common';
import { inject, Injectable } from '@angular/core';
import { LOGIN_URL, SETTINGS_URL } from '../../domain/constants/app-paths.constants';
import {
  BAR_CLOSE_URL,
  BAR_CONTRACT_PARAMETER,
  BAR_CONTRACT_VALUE,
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
  private readonly keptPage = inject(KcKeepPageService);

  close(): void {
    this.signalFromBar(BAR_CLOSE_URL);
  }

  escape(): void {
    this.signalFromBar(BAR_ESCAPE_URL);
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
    // The one bar of a frame only asks for the chat window: it names nothing.
    this.signalFromBar(kcShellShowsOneBar(this.document.defaultView) ? BAR_SENT_URL : `${BAR_SENT_URL}?${query.toString()}`);
  }

  login(): void {
    this.navigate(this.inShell() ? BAR_LOGIN_URL : LOGIN_URL);
  }

  toggleAnswer(): void {
    this.signalFromBar(BAR_TOGGLE_ANSWER_URL);
  }

  openSettings(): void {
    this.navigate(this.inShell() ? BAR_SETTINGS_URL : SETTINGS_URL);
  }

  readyIfInShell(): void {
    const query = new URLSearchParams({ [BAR_CONTRACT_PARAMETER]: BAR_CONTRACT_VALUE });
    this.signalFromBar(`${BAR_READY_URL}?${query.toString()}`);
  }

  dragIfInShell(): void {
    this.signalFromBar(BAR_DRAG_URL);
  }

  inShellWindow(): boolean {
    return isShellWindow(this.document.defaultView);
  }

  openMicPrivacy(): void {
    if (this.inShellWindow()) this.navigate(SHELL_MIC_PRIVACY_URL);
  }

  private signalFromBar(url: string): void {
    if (this.inShell()) this.navigate(url);
  }

  private inShell(): boolean {
    if (this.inShellWindow()) return true;
    const search = this.document.defaultView?.location.search ?? '';
    return new URLSearchParams(search).get(BAR_SHELL_PARAMETER) === BAR_SHELL_VALUE;
  }

  private navigate(url: string): void {
    const assign = (): void => this.document.defaultView?.location.assign(url);
    if (this.inShell()) this.keptPage.run(assign);
    else assign();
  }
}
