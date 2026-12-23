// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { PrivacyComponent } from './privacy.component';

describe('PrivacyComponent', () => {
  let root: HTMLElement;
  const texts = () => [...root.querySelectorAll('p')].map((paragraph) => paragraph.textContent?.trim());

  afterEach(() => TestBed.resetTestingModule());

  const open = (serverMode: boolean) => {
    TestBed.configureTestingModule({
      imports: [TranslateModule.forRoot()],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    const fixture = TestBed.createComponent(PrivacyComponent);
    root = fixture.nativeElement;
    TestBed.inject(HttpTestingController).expectOne('/api/session').flush({
      state: 'SignedOut', passwordMinLength: 12, passwordMaxLength: 128, setupCodeRequired: serverMode, secondFactorRequired: serverMode,
      passkeysEnabled: false, serverMode,
    });
    fixture.detectChanges();
  };

  it('describes the storage of a server install on a server', () => {
    open(true);

    expect(texts()).toContain('privacy.storage-files-server');
    expect(texts()).toContain('privacy.storage-key-server');
    expect(texts()).not.toContain('privacy.storage-files');
  });

  it('keeps the local texts for a local install', () => {
    open(false);

    expect(texts()).toContain('privacy.storage-files');
    expect(texts()).not.toContain('privacy.storage-files-server');
  });
});
