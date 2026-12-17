// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The error display Klacks.Common uses in Pennino: an error text key becomes an error toast in the current language. The library
 * takes its notifier as a value before the injector exists, so the toast and the translations are bound once at app start (bind);
 * an error before that is not shown (the library reports only after its first server request, which starts later).
 * @param toast - Pennino's toast list
 * @param translate - Translates the key into the current UI language
 */
import { KcNotifier } from '@klacks/common/core';
import { TranslateService } from '@ngx-translate/core';
import { ToastService } from './toast.service';

export class ToastKcNotifier implements KcNotifier {
  private show: ((textKey: string) => void) | null = null;

  bind(toast: ToastService, translate: TranslateService): void {
    this.show = (textKey) => toast.showError(translate.instant(textKey));
  }

  error(textKey: string): void {
    this.show?.(textKey);
  }
}
