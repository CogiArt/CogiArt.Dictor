// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The section "My details" of the settings: sender block, place, country, signature and the default document language. Dictor puts
 * them into every letter and offer it writes; the model never gets sender, place and signature. The country sets how dates and
 * amounts are written; languages and countries come from the server and are named and sorted in the UI language by the browser. Saving stores them on the server (nothing in the browser).
 */
import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { kcReportUnsavedInput } from '@cogiart/common/core';
import { FormsModule } from '@angular/forms';
import { KcSettingsCardComponent } from '@cogiart/common/frame';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { LanguageService } from '@cogiart/common/language';
import { finalize } from 'rxjs';
import { ProfileService } from '../../../application/settings/profile.service';
import { apiErrorKey } from '../../../application/shared/api-error.helper';
import {
  DEFAULT_DOCUMENT_LANGUAGE,
  DEFAULT_PROFILE_COUNTRY,
  PROFILE_PLACE_MAX_LENGTH,
} from '../../../domain/constants/document-languages.constants';
import { byDisplayName } from '../../../domain/helpers/display-name.helper';
import { FIELD_MAX_LENGTH } from '../../../domain/constants/order-limits.constants';
import { ProfileDetails } from '../../../domain/models/settings/profile-details.interface';
import { ToastService } from '../../toast/toast.service';

const SAVED_KEY = 'settings.saved';

@Component({
  selector: 'app-profile-settings',
  imports: [KcSettingsCardComponent, TranslateModule, FormsModule],
  templateUrl: './profile-settings.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProfileSettingsComponent implements OnInit {
  private readonly profiles = inject(ProfileService);
  private readonly toast = inject(ToastService);
  private readonly translate = inject(TranslateService);
  private readonly uiLanguage = inject(LanguageService).language;

  readonly fieldMaxLength = FIELD_MAX_LENGTH;
  readonly placeMaxLength = PROFILE_PLACE_MAX_LENGTH;
  private readonly languageCodes = signal<readonly string[]>([DEFAULT_DOCUMENT_LANGUAGE]);
  private readonly countryCodes = signal<readonly string[]>([DEFAULT_PROFILE_COUNTRY]);
  readonly languages = computed(() => byDisplayName(this.languageCodes(), 'language', this.uiLanguage()));
  readonly countries = computed(() => byDisplayName(this.countryCodes(), 'region', this.uiLanguage()));

  readonly sender = signal('');
  readonly place = signal('');
  readonly country = signal(DEFAULT_PROFILE_COUNTRY);
  readonly signature = signal('');
  readonly language = signal(DEFAULT_DOCUMENT_LANGUAGE);
  readonly loaded = signal(false);
  readonly busy = signal(false);
  readonly errorKey = signal<string | null>(null);
  private readonly stored = signal('');

  constructor() {
    kcReportUnsavedInput({ input: () => this.loaded() && this.entered() !== this.stored() });
  }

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
      .save({
        sender: this.sender(),
        place: this.place().trim(),
        country: this.country(),
        signature: this.signature(),
        language: this.language(),
      })
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: (profile) => {
          this.accept(profile);
          this.toast.showSuccess(this.translate.instant(SAVED_KEY));
        },
        error: (error: unknown) => this.errorKey.set(apiErrorKey(error)),
      });
  }

  private accept(profile: ProfileDetails): void {
    this.sender.set(profile.sender);
    this.place.set(profile.place);
    this.signature.set(profile.signature);
    this.languageCodes.set(profile.languages);
    this.countryCodes.set(profile.countries);
    this.language.set(profile.languages.includes(profile.language) ? profile.language : DEFAULT_DOCUMENT_LANGUAGE);
    this.country.set(profile.countries.includes(profile.country) ? profile.country : DEFAULT_PROFILE_COUNTRY);
    this.stored.set(this.entered());
    this.loaded.set(true);
  }

  private entered(): string {
    return JSON.stringify([this.sender(), this.place(), this.country(), this.signature(), this.language()]);
  }
}
