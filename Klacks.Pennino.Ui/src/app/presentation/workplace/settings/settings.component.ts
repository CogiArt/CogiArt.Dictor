// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Settings: the owner's own details (section "My details"), then the language model (preset DeepSeek, OpenAI, local or custom; base URL, model name and the API key, which is never shown
 * again: the field stays empty and "key saved" tells that one is stored), its test call and its deletion, then the UI language and
 * the colour theme. Saving with an empty key field keeps the stored key while scheme, host and port stay the same; the page warns
 * when the host changes without a new key (the API then drops the key), and when the base URL is plain http to another computer
 * (the key and the texts would go unencrypted through the network; allowed, because a model in the own network is wanted). Removing the key sends an empty key.
 */
import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { finalize, Observable } from 'rxjs';
import { LanguageService } from '../../../application/preferences/language.service';
import { ThemeService } from '../../../application/preferences/theme.service';
import { LlmSettingsService } from '../../../application/settings/llm-settings.service';
import { apiErrorKey, modelFailureKey } from '../../../application/shared/api-error.helper';
import { CUSTOM_PRESET_KEY, CUSTOM_PRESET_LABEL_KEY } from '../../../domain/constants/llm-presets.constants';
import { API_KEY_MAX_LENGTH, FIELD_MAX_LENGTH, MODEL_NAME_MAX_LENGTH } from '../../../domain/constants/order-limits.constants';
import { THEME_OPTIONS } from '../../../domain/constants/theme-options.constants';
import { CORE_LANGUAGES, LANGUAGE_DISPLAY_NAMES } from '../../../domain/constants/ui-languages.constants';
import { sendsKeyInClearText } from '../../../domain/helpers/clear-text-model-url.helper';
import { sameOrigin } from '../../../domain/helpers/same-origin-host.helper';
import { ThemeMode } from '../../../domain/models/preferences/theme-mode.type';
import { UiLanguage } from '../../../domain/models/preferences/ui-language.type';
import { LlmSettings } from '../../../domain/models/settings/llm-settings.interface';
import { COMMAND_ICONS } from '../../shared/icon-command/command-icons.constants';
import { IconCommandDirective } from '../../shared/icon-command/icon-command.directive';
import { NoAutofillDirective } from '../../shared/no-autofill/no-autofill.directive';
import { ToastService } from '../../toast/toast.service';
import { ProfileSettingsComponent } from './profile-settings.component';

const SAVED_KEY = 'settings.saved';
const KEY_REMOVED_KEY = 'settings.key-removed';
const DELETED_KEY = 'settings.deleted';
const TEST_OK_KEY = 'settings.test-ok';

@Component({
  selector: 'app-settings',
  imports: [TranslateModule, FormsModule, FaIconComponent, IconCommandDirective, NoAutofillDirective, ProfileSettingsComponent],
  templateUrl: './settings.component.html',
  styleUrl: './settings.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SettingsComponent implements OnInit {
  private readonly llm = inject(LlmSettingsService);
  private readonly toast = inject(ToastService);
  private readonly translate = inject(TranslateService);
  protected readonly languageService = inject(LanguageService);
  protected readonly themeService = inject(ThemeService);

  readonly icons = COMMAND_ICONS;
  readonly customPresetKey = CUSTOM_PRESET_KEY;
  readonly customPresetLabelKey = CUSTOM_PRESET_LABEL_KEY;
  readonly urlMaxLength = FIELD_MAX_LENGTH;
  readonly modelMaxLength = MODEL_NAME_MAX_LENGTH;
  readonly keyMaxLength = API_KEY_MAX_LENGTH;
  readonly languages = CORE_LANGUAGES;
  readonly languageNames = LANGUAGE_DISPLAY_NAMES;
  readonly themes = THEME_OPTIONS;

  readonly settings = signal<LlmSettings | null>(null);
  readonly preset = signal(CUSTOM_PRESET_KEY);
  readonly baseUrl = signal('');
  readonly modelName = signal('');
  readonly apiKey = signal('');
  readonly busy = signal(false);
  readonly confirmDelete = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly testResultKey = signal<string | null>(null);

  readonly clearTextWarning = computed(() => sendsKeyInClearText(this.baseUrl()));

  readonly hostChangeDropsKey = computed(() => {
    const settings = this.settings();
    return (
      settings !== null &&
      settings.hasKey &&
      settings.baseUrl !== null &&
      this.apiKey() === '' &&
      !sameOrigin(settings.baseUrl, this.baseUrl())
    );
  });

  ngOnInit(): void {
    this.llm.get().subscribe({
      next: (settings) => this.accept(settings),
      error: (error: unknown) => this.errorKey.set(apiErrorKey(error)),
    });
  }

  choosePreset(key: string): void {
    this.preset.set(key);
    const preset = this.settings()?.presets.find((candidate) => candidate.key === key);
    if (preset) {
      this.baseUrl.set(preset.baseUrl);
      this.modelName.set(preset.modelName);
    }
  }

  save(event: Event): void {
    event.preventDefault();
    const key = this.apiKey();
    const request = { preset: this.preset(), baseUrl: this.baseUrl().trim(), modelName: this.modelName().trim() };
    this.send(this.llm.save(key === '' ? request : { ...request, apiKey: key }), SAVED_KEY);
  }

  removeKey(): void {
    this.send(this.llm.removeKey({ preset: this.preset(), baseUrl: this.baseUrl().trim(), modelName: this.modelName().trim() }), KEY_REMOVED_KEY);
  }

  deleteSettings(): void {
    this.send(this.llm.remove(), DELETED_KEY);
  }

  test(): void {
    if (this.busy()) return;
    this.busy.set(true);
    this.testResultKey.set(null);
    this.errorKey.set(null);
    this.llm
      .test()
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: (result) => this.testResultKey.set(result.ok ? TEST_OK_KEY : modelFailureKey(result.error)),
        error: (error: unknown) => this.errorKey.set(apiErrorKey(error)),
      });
  }

  setLanguage(language: UiLanguage): void {
    this.languageService.setLanguage(language);
  }

  setTheme(theme: ThemeMode): void {
    this.themeService.setTheme(theme);
  }

  private send(action: Observable<LlmSettings>, doneKey: string): void {
    if (this.busy()) return;
    this.busy.set(true);
    this.errorKey.set(null);
    this.testResultKey.set(null);
    action.pipe(finalize(() => this.busy.set(false))).subscribe({
      next: (settings) => {
        this.accept(settings);
        this.toast.showSuccess(this.translate.instant(doneKey));
      },
      error: (error: unknown) => this.errorKey.set(apiErrorKey(error)),
    });
  }

  private accept(settings: LlmSettings): void {
    this.settings.set(settings);
    this.preset.set(settings.preset ?? CUSTOM_PRESET_KEY);
    this.baseUrl.set(settings.baseUrl ?? '');
    this.modelName.set(settings.modelName ?? '');
    this.apiKey.set('');
    this.confirmDelete.set(false);
  }
}
