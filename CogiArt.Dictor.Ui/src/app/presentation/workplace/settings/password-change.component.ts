// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Card "Passwort ändern" of the section "Anmeldung und Sicherheit": the current password, the new one twice. The API of CogiArt.Common
 * asks for a fresh sign-in first when the last sign-in is older than a few minutes (403 with X-Kc-Fresh-Sign-In): then the step-up
 * panel opens and the owner sends the change again. A wrong current password is 422, a brake 429 with the seconds. Success ends every
 * other session of the owner (this one stays signed in) and empties the fields. Passwords live only in the signals of this card and
 * are cleared after every answer, except a fresh-sign-in refusal (nothing was checked yet, the owner sends the same values again),
 * and as soon as the person signs out or the session has ended, which also closes the step-up panel.
 * @param current - The password in use
 * @param next - The new password
 * @param repeat - The new password once more
 * @param stepUp - True while the step-up panel is open
 * @param error - The refusal to show (i18n key and parameters); null while none
 */
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { KcSettingsCardComponent } from '@cogiart/common/frame';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { AuthErrorText, authErrorText, authFailure, kcForgetOnSessionEnd } from '@cogiart/common/auth';
import { kcReportUnsavedInput, statusOf } from '@cogiart/common/core';
import { finalize } from 'rxjs';
import { SessionService } from '../../../application/session/session.service';
import { HttpStatus } from '../../../domain/constants/http-status.constants';
import { StepUpPanelComponent } from '../../shared/step-up-panel/step-up-panel.component';
import { ToastService } from '../../toast/toast.service';

const CURRENT_WRONG_KEY = 'settings.security.password-current-wrong';
const TOO_SHORT_KEY = 'settings.security.password-too-short';
const MISMATCH_KEY = 'auth.error.password-mismatch';
const CHANGED_KEY = 'settings.security.password-changed';
const STEPPED_UP_KEY = 'auth.step-up.done';

@Component({
  selector: 'app-password-change',
  imports: [KcSettingsCardComponent, TranslateModule, FormsModule, StepUpPanelComponent],
  templateUrl: './password-change.component.html',
  styleUrl: './password-change.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PasswordChangeComponent {
  private readonly session = inject(SessionService);
  private readonly toast = inject(ToastService);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);

  readonly minLength = this.session.passwordMinLength;
  readonly maxLength = this.session.passwordMaxLength;
  readonly current = signal('');
  readonly next = signal('');
  readonly repeat = signal('');
  readonly busy = signal(false);
  readonly stepUp = signal(false);
  readonly error = signal<AuthErrorText | null>(null);

  constructor() {
    const typed = (): boolean => [this.current(), this.next(), this.repeat()].some((value) => value !== '');
    kcReportUnsavedInput({ input: typed });
    kcForgetOnSessionEnd(
      () => typed() || this.stepUp(),
      () => {
        this.stepUp.set(false);
        this.clear();
      },
    );
  }

  submit(event: Event): void {
    event.preventDefault();
    if (this.busy()) return;
    const refusal = this.localRefusal();
    if (refusal !== null) {
      this.error.set({ key: refusal, params: { min: this.minLength() } });
      return;
    }
    this.busy.set(true);
    this.error.set(null);
    this.session
      .changePassword(this.current(), this.next())
      .pipe(
        finalize(() => {
          this.busy.set(false);
          if (!this.stepUp()) this.clear();
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => this.changed(),
        error: (error: unknown) => this.refused(error),
      });
  }

  steppedUp(): void {
    this.stepUp.set(false);
    this.error.set({ key: STEPPED_UP_KEY, params: {} });
  }

  closeStepUp(): void {
    this.stepUp.set(false);
  }

  private changed(): void {
    this.stepUp.set(false);
    this.toast.showSuccess(this.translate.instant(CHANGED_KEY));
  }

  private localRefusal(): string | null {
    if (this.current() === '' || this.next().length < this.minLength()) return TOO_SHORT_KEY;
    return this.next() === this.repeat() ? null : MISMATCH_KEY;
  }

  private refused(error: unknown): void {
    const failure = authFailure(error);
    this.stepUp.set(failure.freshSignInRequired);
    const wrongCurrent = statusOf(error) === HttpStatus.UNPROCESSABLE_ENTITY;
    this.error.set(wrongCurrent ? { key: CURRENT_WRONG_KEY, params: {} } : authErrorText(failure));
  }

  private clear(): void {
    this.current.set('');
    this.next.set('');
    this.repeat.set('');
  }
}
