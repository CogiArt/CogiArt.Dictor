// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The CogiArt.Common providers a component spec needs when it renders the order input (its microphone is the library's speech input):
 * the library configuration as in Dictor and the given stand-in for the speech routes, so no request leaves the spec.
 * @param api - The stand-in of the speech routes
 */
import { EnvironmentProviders, Provider } from '@angular/core';
import { provideCogiArtCommon } from '@cogiart/common/core';
import { DataSpeechService } from '@cogiart/common/speech';
import { DICTOR_APP_NAME, DICTOR_STORAGE_PREFIX } from '../domain/constants/cogiart-common.constants';
import { CORE_LANGUAGES } from '../domain/constants/ui-languages.constants';
import { FakeSpeechApi } from './fake-speech-api.testing';

export const speechTesting = (api: FakeSpeechApi = new FakeSpeechApi()): (Provider | EnvironmentProviders)[] => [
  provideCogiArtCommon({
    storagePrefix: DICTOR_STORAGE_PREFIX,
    appName: DICTOR_APP_NAME,
    supportedLanguages: CORE_LANGUAGES,
    notifier: { error: () => undefined },
  }),
  { provide: DataSpeechService, useValue: api },
];
