// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The step-up of Dictor's own settings (password change, creating an MCP token): the step-up form of CogiArt.Common (password and,
 * when the owner has an authenticator, its current code) plus a cancel command. Whether the code is asked for is read fresh from
 * GET /api/session when the panel opens, because the authenticator may have been set up on this page a moment ago. The typed values
 * live only in the library form.
 * @param confirmed - The API accepted the step-up; the owner repeats the action
 * @param cancelled - The owner closed the panel without a step-up
 */
import { ChangeDetectionStrategy, Component, DestroyRef, inject, OnInit, output } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslateModule } from '@ngx-translate/core';
import { KcStepUpFormComponent } from '@cogiart/common/auth';
import { SessionService } from '../../../application/session/session.service';
import { KcRefuseHeldKeyDirective } from '@cogiart/common/core';

@Component({
  selector: 'app-step-up-panel',
  imports: [KcRefuseHeldKeyDirective, TranslateModule, KcStepUpFormComponent],
  templateUrl: './step-up-panel.component.html',
  styleUrl: './step-up-panel.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StepUpPanelComponent implements OnInit {
  readonly confirmed = output<void>();
  readonly cancelled = output<void>();

  private readonly session = inject(SessionService);
  private readonly destroyRef = inject(DestroyRef);
  readonly needsCode = this.session.secondFactorRequired;

  ngOnInit(): void {
    this.session.refresh().pipe(takeUntilDestroyed(this.destroyRef)).subscribe();
  }
}
