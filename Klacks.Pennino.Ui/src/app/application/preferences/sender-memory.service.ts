// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Remembers the sender block of the order form in the browser, as a convenience: the owner types the own address once. Only the
 * sender is kept, never the recipient or the text.
 * @param value - The sender block to remember; an empty one is forgotten
 */
import { inject, Injectable } from '@angular/core';
import { StorageKeys } from '../../domain/constants/storage-keys.constants';
import { PreferenceStorageService } from '../../infrastructure/storage/preference-storage.service';

@Injectable({ providedIn: 'root' })
export class SenderMemoryService {
  private readonly storage = inject(PreferenceStorageService);

  read(): string {
    return this.storage.read(StorageKeys.SENDER) ?? '';
  }

  remember(value: string): void {
    if (value.trim() === '') {
      this.storage.remove(StorageKeys.SENDER);
      return;
    }
    this.storage.write(StorageKeys.SENDER, value);
  }
}
