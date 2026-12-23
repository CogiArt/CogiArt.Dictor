// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The filed letters, newest first: date, subject, the start of the SHA-256 and the download of exactly the released Word bytes.
 */
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { TranslateModule } from '@ngx-translate/core';
import { LanguageService } from '@cogiart/common/language';
import { KcNoteCardComponent, KcPageTitleComponent } from '@cogiart/common/frame';
import { FilingsService } from '../../../application/filings/filings.service';
import { apiErrorKey } from '../../../application/shared/api-error.helper';
import { shortHash } from '../../../domain/helpers/short-hash.helper';
import { Filing } from '../../../domain/models/orders/filing.interface';
import { LocalizedDateTimePipe } from '../../shared/formats/localized-date-time.pipe';
import { COMMAND_ICONS } from '../../shared/icon-command/command-icons.constants';
import { IconCommandDirective } from '../../shared/icon-command/icon-command.directive';

@Component({
  selector: 'app-filed',
  imports: [TranslateModule, LocalizedDateTimePipe, FaIconComponent, IconCommandDirective, KcNoteCardComponent, KcPageTitleComponent],
  templateUrl: './filed.component.html',
  styleUrl: './filed.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FiledComponent implements OnInit {
  private readonly filings = inject(FilingsService);

  readonly icons = COMMAND_ICONS;
  readonly language = inject(LanguageService).language;
  readonly shortHash = shortHash;
  readonly list = signal<Filing[] | null>(null);
  readonly errorKey = signal<string | null>(null);

  ngOnInit(): void {
    this.filings.list().subscribe({
      next: (filings) => this.list.set(filings),
      error: (error: unknown) => this.errorKey.set(apiErrorKey(error)),
    });
  }

  download(filing: Filing): void {
    this.filings.download(filing.id);
  }
}
