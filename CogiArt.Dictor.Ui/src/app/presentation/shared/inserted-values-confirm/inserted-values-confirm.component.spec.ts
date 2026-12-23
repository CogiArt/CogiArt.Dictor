// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { TestBed } from '@angular/core/testing';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { InsertedValuesConfirmComponent } from './inserted-values-confirm.component';

describe('InsertedValuesConfirmComponent', () => {
  afterEach(() => TestBed.resetTestingModule());

  it('lets no held Enter give the consent', () => {
    TestBed.configureTestingModule({ imports: [InsertedValuesConfirmComponent], providers: [englishTranslation()] });
    useEnglish();
    const fixture = TestBed.createComponent(InsertedValuesConfirmComponent);
    fixture.detectChanges();
    const button = (fixture.nativeElement as HTMLElement).querySelector('#inserted-values-confirm')!;
    const event = new KeyboardEvent('keydown', { key: 'Enter', repeat: true, bubbles: true, cancelable: true });

    button.dispatchEvent(event);

    expect(event.defaultPrevented).toBe(true);
  });
});
