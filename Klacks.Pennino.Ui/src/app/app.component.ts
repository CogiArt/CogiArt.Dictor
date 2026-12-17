// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Root component: hosts the router outlet and the toast host. A file dragged over a page outside a drop zone is refused here, so
 * that dropping it never makes the browser or the shell window open the file in place of Pennino (drop zones handle their drop first).
 */
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { ToastHostComponent } from './presentation/toast/toast-host/toast-host.component';

const FILES_TYPE = 'Files';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, ToastHostComponent],
  template: '<router-outlet /><app-toast-host />',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(document:dragover)': 'refuseFileDrop($event)',
    '(document:drop)': 'refuseFileDrop($event)',
  },
})
export class AppComponent {
  refuseFileDrop(event: DragEvent): void {
    if (event.defaultPrevented || !(event.dataTransfer?.types.includes(FILES_TYPE) ?? false)) return;
    event.preventDefault();
    if (event.dataTransfer) event.dataTransfer.dropEffect = 'none';
  }
}
