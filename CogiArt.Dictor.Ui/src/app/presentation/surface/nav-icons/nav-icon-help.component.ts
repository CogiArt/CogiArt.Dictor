// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The "help" symbol of Dictor's rail, painted in the colour of the link that holds it.
 */
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faCircleQuestion } from '@fortawesome/free-solid-svg-icons';

@Component({
  selector: 'app-nav-icon-help',
  imports: [FaIconComponent],
  template: '<fa-icon [icon]="icon" size="xl" aria-hidden="true" />',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NavIconHelpComponent {
  readonly icon = faCircleQuestion;
}
