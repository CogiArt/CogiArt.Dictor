// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Dictor's toasts on the shared ones of CogiArt.Common: a confirmation is a message, an error an alarm that stays until it is
 * closed. Inside a frame the frame draws them. Texts are shown exactly as given: the caller passes the already translated text.
 * The list is emptied when the session becomes signed out, because a toast can carry a letter subject.
 * @param toasts - The toasts shown now, where no frame draws them
 * @param showSuccess - Shows a confirmation with the given text
 * @param showError - Shows an error with the given text
 * @param showAction - Shows a confirmation with one button (already translated text); it replaces a toast with the same text,
 * so a second "done" in a row keeps its own undo
 */
import { computed, effect, inject, Injectable, untracked } from '@angular/core';
import { KcToastService } from '@cogiart/common/frame';
import { SessionService } from '../../application/session/session.service';
import { SessionState } from '../../domain/models/session/session-state.type';
import { Toast } from './toast.interface';

const SESSION_ENDED: SessionState = 'SignedOut';

@Injectable({
  providedIn: 'root',
})
export class ToastService {
  private readonly shared = inject(KcToastService);

  readonly toasts = computed<readonly Toast[]>(() => this.shared.toasts().map(({ id, kind, text }) => ({ id, kind, textOrTpl: text })));

  constructor() {
    const session = inject(SessionService);
    effect(() => {
      if (session.state() === SESSION_ENDED) untracked(() => this.shared.clear());
    });
  }

  showSuccess(text: string): void {
    this.shared.message(text);
  }

  showError(text: string): void {
    this.shared.alarm(text);
  }

  showAction(text: string, actionText: string, action: () => void): void {
    this.shared.message(text, { text: actionText, run: action });
  }
}
