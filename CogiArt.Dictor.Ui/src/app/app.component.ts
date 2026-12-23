// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Root component: hosts the router outlet and the toast host. A file dragged over a page outside a drop zone is refused here, so
 * that dropping it never makes the browser or the shell window open the file in place of Dictor (drop zones handle their drop first).
 * Every window but the chat panel takes part in the common sign-out; every one but the bar, which has its own line, shows the notice
 * that unsaved input is still on the page after a sign-out. Where the shell passes the sign-in on, every one but bar and panel also
 * takes the shell's jumps, since a window that listens is asked to open sections instead of being loaded anew.
 */
import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { KcLinkedSignInService, KcSignedOutNoticeComponent } from '@cogiart/common/auth';
import { KcSectionJumpService } from '@cogiart/common/frame';
import { ShellSignOutHostService } from './application/session/shell-sign-out-host.service';
import { isDockedPageUrl, isPanelPageUrl } from './domain/helpers/return-url.helper';
import { ToastHostComponent } from './presentation/toast/toast-host/toast-host.component';

const FILES_TYPE = 'Files';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, ToastHostComponent, KcSignedOutNoticeComponent],
  template: '@if (showsNotice) { <kc-signed-out-notice /> }<router-outlet /><app-toast-host />',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(document:dragover)': 'refuseFileDrop($event)',
    '(document:drop)': 'refuseFileDrop($event)',
  },
})
export class AppComponent {
  private readonly pagePath = inject(DOCUMENT).location.pathname;
  readonly showsNotice = !isDockedPageUrl(this.pagePath);

  constructor() {
    if (!isPanelPageUrl(this.pagePath)) inject(ShellSignOutHostService).start();
    if (!isDockedPageUrl(this.pagePath) && inject(KcLinkedSignInService).takesPart()) inject(KcSectionJumpService).start();
  }

  refuseFileDrop(event: DragEvent): void {
    if (event.defaultPrevented || !(event.dataTransfer?.types.includes(FILES_TYPE) ?? false)) return;
    event.preventDefault();
    if (event.dataTransfer) event.dataTransfer.dropEffect = 'none';
  }
}
