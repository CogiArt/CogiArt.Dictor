// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Composition root of the Dictor web UI: router (route parameters as component inputs), HTTP client with its interceptors
 * (the request-guard header is added before the 401 check sees the request; work that runs without the owner is marked as background), CogiArt.Common (theme and UI language, de/en, browser
 * copies under the prefix dictor., errors as toasts), translations (the library texts merged with Dictor's static language file of
 * the chosen language, Dictor's texts win) and the start of theme and language. Inside a desktop shell window the microphone test of
 * the speech area gets the reset of the microphone permission (the shell does it); in a plain browser it has none. The hint that the
 * local speech service does not answer opens the speech settings (KC_SPEECH_SETTINGS_OPENER, SpeechSettingsOpenerService; the bar
 * provides its own); it never switches to a cloud model by itself. The token card of the MCP area gets the fixed local address tools
 * connect to (KC_MCP_PUBLIC_BASE_URL), not the page's origin, which differs under the development server. A fresh-sign-in refusal of
 * the token creation is Dictor's (KC_ERROR_HANDLED_BY_APP, McpTokenStepUpService): it opens the step-up panel next to the token card
 * instead of the card's generic text; every other error stays with the library. The first page waits until
 * the language file is loaded; the server's values are loaded once the session is signed in. A page whose part cannot be loaded
 * (after an update the old file names are gone) is loaded in full by the library (kcReloadOnChunkError).
 */
import { KC_OWNER_NOTICE_PLACES, SessionStateService } from '@cogiart/common/auth';
import { ApplicationConfig, importProvidersFrom, inject, isDevMode, provideAppInitializer } from '@angular/core';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideRouter, withComponentInputBinding, withNavigationErrorHandler } from '@angular/router';
import { TranslateLoader, TranslateModule, TranslateService } from '@ngx-translate/core';
import {
  KC_ERROR_HANDLED_BY_APP,
  KC_SPEECH_SETTINGS_OPENER,
  kcBackgroundInterceptor,
  KcErrorHandledByApp,
  kcTranslateLoader,
  provideCogiArtCommon,
} from '@cogiart/common/core';
import { KC_CONFIRM_SIGN_IN_PAGE } from '@cogiart/common/confirm';
import { LanguageService } from '@cogiart/common/language';
import { KC_MCP_PUBLIC_BASE_URL } from '@cogiart/common/mcp';
import { kcReloadOnCatalogueError, kcReloadOnChunkError } from '@cogiart/common/reload';
import { ThemeService } from '@cogiart/common/theme';
import { BUILD_INFO_VALUE } from '../build-info';
import { routes } from './app.routes';
import { LibrarySessionStateService } from './application/session/library-session-state.service';
import { followLinkedSourceOnSignIn } from './application/linked/follow-linked-source';
import { loadPreferencesOnSignIn } from './application/preferences/load-preferences-on-sign-in';
import { backgroundRequestsInterceptor } from './application/shared/background-requests.interceptor';
import { McpTokenStepUpService } from './application/session/mcp-token-step-up.service';
import { sessionExpiredInterceptor } from './application/session/session-expired.interceptor';
import { SpeechSettingsOpenerService } from './application/speech/speech-settings-opener.service';
import { LOGIN_URL } from './domain/constants/app-paths.constants';
import { DICTOR_APP_NAME, DICTOR_STORAGE_PREFIX } from './domain/constants/cogiart-common.constants';
import { OWNER_NOTICE_PLACES } from './domain/constants/owner-notice-places.constants';
import { mcpBaseUrl } from './domain/helpers/mcp-base-url.helper';
import { CORE_LANGUAGES, DEFAULT_LANGUAGE } from './domain/constants/ui-languages.constants';
import { dictorRequestInterceptor } from './infrastructure/http/dictor-request.interceptor';
import { DictorTranslateLoader } from './infrastructure/i18n/dictor-translate-loader';
import { shellMicPermissionReset } from './infrastructure/shell/shell-mic-permission-reset';
import { ToastKcNotifier } from './presentation/toast/toast-kc-notifier';
import { ToastService } from './presentation/toast/toast.service';

const notifier = new ToastKcNotifier();

const createTranslateLoader = (): TranslateLoader =>
  kcTranslateLoader(new DictorTranslateLoader(inject(HttpClient), BUILD_INFO_VALUE.buildKey), undefined, kcReloadOnCatalogueError());

const speechSettingsOpener = (): (() => void) => {
  const opener = inject(SpeechSettingsOpenerService);
  return () => opener.open();
};

const mcpTokenStepUp = (): KcErrorHandledByApp => {
  const stepUp = inject(McpTokenStepUpService);
  return (error) => stepUp.handles(error);
};

export const appConfig: ApplicationConfig = {
  providers: [
    provideRouter(routes, withComponentInputBinding(), withNavigationErrorHandler(kcReloadOnChunkError)),
    provideHttpClient(
      withInterceptors([dictorRequestInterceptor, backgroundRequestsInterceptor, kcBackgroundInterceptor, sessionExpiredInterceptor]),
    ),
    provideCogiArtCommon({
      storagePrefix: DICTOR_STORAGE_PREFIX,
      appName: DICTOR_APP_NAME,
      supportedLanguages: CORE_LANGUAGES,
      fallbackLanguage: DEFAULT_LANGUAGE,
      notifier,
      micPermissionReset: shellMicPermissionReset(globalThis.window),
    }),
    { provide: KC_SPEECH_SETTINGS_OPENER, useFactory: speechSettingsOpener },
    { provide: KC_OWNER_NOTICE_PLACES, useValue: OWNER_NOTICE_PLACES },
    { provide: KC_ERROR_HANDLED_BY_APP, useFactory: mcpTokenStepUp },
    { provide: SessionStateService, useClass: LibrarySessionStateService },
    { provide: KC_MCP_PUBLIC_BASE_URL, useFactory: () => mcpBaseUrl(window.location, isDevMode()) },
    importProvidersFrom(
      TranslateModule.forRoot({
        loader: { provide: TranslateLoader, useFactory: createTranslateLoader },
      }),
    ),
    provideAppInitializer(() => {
      notifier.bind(inject(ToastService), inject(TranslateService));
      loadPreferencesOnSignIn();
      followLinkedSourceOnSignIn();
      inject(ThemeService).start();
      return inject(LanguageService).start();
    }),
    { provide: KC_CONFIRM_SIGN_IN_PAGE, useValue: LOGIN_URL },
  ],
};
