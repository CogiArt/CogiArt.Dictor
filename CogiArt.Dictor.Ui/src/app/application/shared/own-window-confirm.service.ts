// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Asks for the owner's yes in a window at Dictor's own address, while Dictor is shown inside another page. On Dictor's own page there is
 * no such window: needed is false and the page sends its request itself. The answer says only that the window is gone; what became of
 * it is read from the server.
 * @param reference - What Dictor's server is asked to confirm (confirm-references.constants)
 */
import { inject, Injectable } from '@angular/core';
import { defer, Observable, of } from 'rxjs';
import { KC_FRAME_OUTSIDE } from '@cogiart/common/frame/outside';
import { DICTOR_APP_NAME } from '../../domain/constants/cogiart-common.constants';
import { CONFIRM_KIND } from '../../domain/constants/confirm-references.constants';

@Injectable({ providedIn: 'root' })
export class OwnWindowConfirmService {
  private readonly outside = inject(KC_FRAME_OUTSIDE, { optional: true });

  readonly needed = this.outside !== null;

  ask(reference: string): Observable<void> {
    const outside = this.outside;
    return outside === null ? of(undefined) : defer(() => outside.confirm({ at: DICTOR_APP_NAME, kind: CONFIRM_KIND, ref: reference }));
  }
}
