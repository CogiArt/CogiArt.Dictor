// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Page service of the input bar for its signals to the desktop shell: a real navigation of the page to a reserved same-origin path, which the shell
 * cancels and turns into an action (a router navigation would stay inside the page and never reach the shell).
 */
import { DOCUMENT } from '@angular/common';
import { inject, Injectable } from '@angular/core';
import { BAR_CLOSE_URL, BAR_LOGIN_URL, BAR_ORDER_PARAMETER, BAR_SENT_URL } from '../../domain/constants/bar-signal.constants';

@Injectable({ providedIn: 'root' })
export class ShellSignalService {
  private readonly document = inject(DOCUMENT);

  close(): void {
    this.navigate(BAR_CLOSE_URL);
  }

  sent(orderId: string): void {
    const query = new URLSearchParams({ [BAR_ORDER_PARAMETER]: orderId });
    this.navigate(`${BAR_SENT_URL}?${query.toString()}`);
  }

  login(): void {
    this.navigate(BAR_LOGIN_URL);
  }

  private navigate(url: string): void {
    this.document.defaultView?.location.assign(url);
  }
}
