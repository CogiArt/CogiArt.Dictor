// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Privacy page, open without a session: describes which data CogiArt Dictor keeps, where it lies, what goes to the model provider,
 * what a connected external AI tool (MCP) can read and do, what never leaves the computer, and how long data stays; links the imprint for the publisher.
 */
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { AppPaths } from '../../../domain/constants/app-paths.constants';

@Component({
  selector: 'app-privacy',
  imports: [TranslateModule, RouterLink],
  templateUrl: './privacy.component.html',
  styleUrl: './privacy.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PrivacyComponent {
  readonly imprintPath = `/${AppPaths.IMPRINT}`;
}
