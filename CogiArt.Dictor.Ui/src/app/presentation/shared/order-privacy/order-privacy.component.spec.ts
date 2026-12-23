// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SessionService } from '../../../application/session/session.service';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { OrderPrivacyComponent } from './order-privacy.component';

describe('OrderPrivacyComponent', () => {
  const serverMode = signal(false);

  const line = (): string => {
    const fixture = TestBed.createComponent(OrderPrivacyComponent);
    fixture.componentRef.setInput('settings', { configured: true, modelName: 'Local Model', local: true });
    fixture.detectChanges();
    return (fixture.nativeElement as HTMLElement).querySelector('#window-privacy')?.textContent?.trim() ?? '';
  };

  beforeEach(() => {
    serverMode.set(false);
    TestBed.configureTestingModule({
      providers: [englishTranslation(), provideRouter([]), { provide: SessionService, useValue: { serverMode } }],
    });
    useEnglish();
  });

  it('says that a model on a loopback address keeps the order on your PC', () => {
    expect(line()).toContain('stay on your PC (Local Model)');
  });

  it('says on a server that it stays on the server', () => {
    serverMode.set(true);

    expect(line()).toContain('stay on the server (Local Model)');
  });
});
