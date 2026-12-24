// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SessionService } from '../../../application/session/session.service';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { OrderPrivacyComponent } from './order-privacy.component';

describe('OrderPrivacyComponent', () => {
  const serverMode = signal(false);
  const signInAtHouse = signal(false);

  const line = (): string => {
    const fixture = TestBed.createComponent(OrderPrivacyComponent);
    fixture.componentRef.setInput('settings', { configured: true, modelName: 'Local Model', local: true });
    fixture.detectChanges();
    return (fixture.nativeElement as HTMLElement).querySelector('#window-privacy')?.textContent?.trim() ?? '';
  };

  beforeEach(() => {
    serverMode.set(false);
    signInAtHouse.set(false);
    TestBed.configureTestingModule({
      providers: [englishTranslation(), provideRouter([]), { provide: SessionService, useValue: { serverMode, signInAtHouse } }],
    });
    useEnglish();
  });

  it('says that a model on a loopback address keeps the order on your PC', () => {
    expect(line()).toContain('stay on your PC (Local Model)');
  });

  it('offers to take providers from another app only where the sign-in is not at the house', () => {
    const link = (): Element | null => {
      const fixture = TestBed.createComponent(OrderPrivacyComponent);
      fixture.componentRef.setInput('settings', { configured: false, modelName: null, local: false });
      fixture.detectChanges();
      return (fixture.nativeElement as HTMLElement).querySelector('#window-link-providers');
    };

    expect(link()).not.toBeNull();
    signInAtHouse.set(true);
    expect(link()).toBeNull();
  });

  it('says on a server that it stays on the server', () => {
    serverMode.set(true);

    expect(line()).toContain('stay on the server (Local Model)');
  });
});
