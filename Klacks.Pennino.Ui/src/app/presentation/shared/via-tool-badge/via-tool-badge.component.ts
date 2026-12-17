// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Small badge that marks what an external AI tool wrote: "via {label} (…{suffix})" with the label of the tool's key and the last
 * four characters of that key. Shown on the owner's messages in the window /w and on the orders in the drafts list.
 * @param viaTool - The origin marker the API sends with the message or the order
 */
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslateModule } from '@ngx-translate/core';
import { ViaTool } from '../../../domain/models/orders/via-tool.interface';

@Component({
  selector: 'app-via-tool-badge',
  imports: [TranslateModule],
  templateUrl: './via-tool-badge.component.html',
  styleUrl: './via-tool-badge.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ViaToolBadgeComponent {
  readonly viaTool = input.required<ViaTool>();
}
