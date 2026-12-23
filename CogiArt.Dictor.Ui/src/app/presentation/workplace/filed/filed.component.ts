// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The filed letters, newest first, one note card each: subject, filing date, the start of the SHA-256, that there is nothing to do
 * and the download of exactly the released bytes.
 */
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { TranslateModule } from '@ngx-translate/core';
import { LanguageService } from '@cogiart/common/language';
import { KcIconTrayComponent, KcNoteCardComponent, KcPageTitleComponent } from '@cogiart/common/frame';
import { FilingsService } from '../../../application/filings/filings.service';
import { ListQueryStore } from '../../../application/orders/list-query.store';
import { OrderOverviewStore } from '../../../application/orders/order-overview.store';
import { filingFields, matchesTerm } from '../../../domain/helpers/list-match.helper';
import { shortHash } from '../../../domain/helpers/short-hash.helper';
import { Filing } from '../../../domain/models/orders/filing.interface';
import { LocalizedDateTimePipe } from '../../shared/formats/localized-date-time.pipe';
import { COMMAND_ICONS } from '../../shared/icon-command/command-icons.constants';
import { IconCommandDirective } from '../../shared/icon-command/icon-command.directive';

@Component({
  selector: 'app-filed',
  imports: [TranslateModule, LocalizedDateTimePipe, FaIconComponent, IconCommandDirective, KcIconTrayComponent, KcNoteCardComponent, KcPageTitleComponent],
  templateUrl: './filed.component.html',
  styleUrl: './filed.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FiledComponent {
  private readonly filings = inject(FilingsService);
  private readonly overview = inject(OrderOverviewStore);
  private readonly query = inject(ListQueryStore);

  readonly icons = COMMAND_ICONS;
  readonly language = inject(LanguageService).language;
  readonly shortHash = shortHash;
  readonly emptyKey = computed(() => (this.overview.filings()?.length ? 'list.nothing-found' : 'filed.empty'));
  readonly list = computed(() => this.overview.filings()?.filter((filing) => matchesTerm(this.query.term(), filingFields(filing))) ?? null);
  readonly errorKey = this.overview.filingsErrorKey;

  download(filing: Filing): void {
    this.filings.download(filing.id);
  }
}
