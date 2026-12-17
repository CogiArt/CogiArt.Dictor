// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The section "My details" of the settings: sender block, place, signature and the default document language. Pennino puts them
 * into every letter and offer it writes; the model never gets them. Saving stores them on the server (nothing in the browser).
 */
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { finalize } from 'rxjs';
import { ProfileService } from '../../../application/settings/profile.service';
import { apiErrorKey } from '../../../application/shared/api-error.helper';
import {
  DEFAULT_DOCUMENT_LANGUAGE,
  DOCUMENT_LANGUAGES,
  PROFILE_PLACE_MAX_LENGTH,
} from '../../../domain/constants/document-languages.constants';
import { FIELD_MAX_LENGTH } from '../../../domain/constants/order-limits.constants';
import { LANGUAGE_DISPLAY_NAMES } from '../../../domain/constants/ui-languages.constants';
import { Profile } from '../../../domain/models/settings/profile.interface';
import { ToastService } from '../../toast/toast.service';

const SAVED_KEY = 'settings.saved';

@Component({
  selector: 'app-profile-settings',
  imports: [TranslateModule, FormsModule],
  templateUrl: './profile-settings.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProfileSettingsComponent implements OnInit {
  private readonly profiles = inject(ProfileService);
  private readonly toast = inject(ToastService);
  private readonly translate = inject(TranslateService);

  readonly fieldMaxLength = FIELD_MAX_LENGTH;
  readonly placeMaxLength = PROFILE_PLACE_MAX_LENGTH;
  readonly languages = DOCUMENT_LANGUAGES;
  readonly languageNames: Readonly<Record<string, string>> = LANGUAGE_DISPLAY_NAMES;

  readonly sender = signal('');
  readonly place = signal('');
  readonly signature = signal('');
  readonly language = signal(DEFAULT_DOCUMENT_LANGUAGE);
  readonly loaded = signal(false);
  readonly busy = signal(false);
  readonly errorKey = signal<string | null>(null);

  ngOnInit(): void {
    this.profiles.get().subscribe({
      next: (profile) => this.accept(profile),
      error: (error: unknown) => this.errorKey.set(apiErrorKey(error)),
    });
  }

  save(event: Event): void {
    event.preventDefault();
    if (this.busy()) return;
    this.busy.set(true);
    this.errorKey.set(null);
    this.profiles
      .save({ sender: this.sender(), place: this.place().trim(), signature: this.signature(), language: this.language() })
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: (profile) => {
          this.accept(profile);
          this.toast.showSuccess(this.translate.instant(SAVED_KEY));
        },
        error: (error: unknown) => this.errorKey.set(apiErrorKey(error)),
      });
  }

  private accept(profile: Profile): void {
    this.sender.set(profile.sender);
    this.place.set(profile.place);
    this.signature.set(profile.signature);
    this.language.set(DOCUMENT_LANGUAGES.includes(profile.language) ? profile.language : DEFAULT_DOCUMENT_LANGUAGE);
    this.loaded.set(true);
  }
}
