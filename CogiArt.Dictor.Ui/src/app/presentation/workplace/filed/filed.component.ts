// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The filed letters, newest first, one note card each: subject, filing date, kind and file format as labels, the first words, the
 * start of the SHA-256, that there is nothing to do and the download of exactly the released bytes.
 */
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { LanguageService } from '@cogiart/common/language';
import { KcIconTrayComponent, KcNoteCardComponent, KcPageTitleComponent } from '@cogiart/common/frame';
import { FilingsService } from '../../../application/filings/filings.service';
import { ListQueryStore } from '../../../application/orders/list-query.store';
import { OrderOverviewStore } from '../../../application/orders/order-overview.store';
import { filingFields, filingMatchesFilter, matchesTerm } from '../../../domain/helpers/list-match.helper';
import { shortHash } from '../../../domain/helpers/short-hash.helper';
import { Filing } from '../../../domain/models/orders/filing.interface';
import { FORMAT_LABEL_KEYS } from '../draft-card/format-label-keys.constants';
import { LocalizedDateTimePipe } from '../../shared/formats/localized-date-time.pipe';
import { COMMAND_ICONS } from '../../shared/icon-command/command-icons.constants';
import { IconCommandDirective } from '../../shared/icon-command/icon-command.directive';
import { OrderSubjectPipe } from '../../shared/formats/order-subject.pipe';

@Component({
  selector: 'app-filed',
  imports: [OrderSubjectPipe, TranslateModule, LocalizedDateTimePipe, FaIconComponent, IconCommandDirective, KcIconTrayComponent, KcNoteCardComponent, KcPageTitleComponent],
  templateUrl: './filed.component.html',
  styleUrl: './filed.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FiledComponent {
  private readonly filings = inject(FilingsService);
  private readonly overview = inject(OrderOverviewStore);
  private readonly query = inject(ListQueryStore);
  private readonly translate = inject(TranslateService);

  readonly icons = COMMAND_ICONS;
  readonly language = inject(LanguageService).language;
  readonly shortHash = shortHash;
  readonly formatKeys = FORMAT_LABEL_KEYS;
  readonly emptyKey = computed(() => (this.overview.filings()?.length ? 'list.nothing-found' : 'filed.empty'));
  readonly list = computed(
    () =>
      this.overview
        .filings()
        ?.filter((filing) => filingMatchesFilter(filing, this.query.filter()) && matchesTerm(this.query.term(), this.fieldsOf(filing))) ?? null,
  );

  private fieldsOf(filing: Filing): (string | null | undefined)[] {
    return [...filingFields(filing), this.translate.instant(`templates.${filing.templateKey}.name`)];
  }
  readonly errorKey = this.overview.filingsErrorKey;

  download(filing: Filing): void {
    this.filings.download(filing.id);
  }
}
