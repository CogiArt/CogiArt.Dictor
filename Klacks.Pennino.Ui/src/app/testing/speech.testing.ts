// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The Klacks.Common providers a component spec needs when it renders the order input (its microphone is the library's speech input):
 * the library configuration as in Pennino and the given stand-in for the speech routes, so no request leaves the spec.
 * @param api - The stand-in of the speech routes
 */
import { EnvironmentProviders, Provider } from '@angular/core';
import { provideKlacksCommon } from '@klacks/common/core';
import { DataSpeechService } from '@klacks/common/speech';
import { PENNINO_APP_NAME, PENNINO_STORAGE_PREFIX } from '../domain/constants/klacks-common.constants';
import { CORE_LANGUAGES } from '../domain/constants/ui-languages.constants';
import { FakeSpeechApi } from './fake-speech-api.testing';

export const speechTesting = (api: FakeSpeechApi = new FakeSpeechApi()): (Provider | EnvironmentProviders)[] => [
  provideKlacksCommon({
    storagePrefix: PENNINO_STORAGE_PREFIX,
    appName: PENNINO_APP_NAME,
    supportedLanguages: CORE_LANGUAGES,
    notifier: { error: () => undefined },
  }),
  { provide: DataSpeechService, useValue: api },
];
