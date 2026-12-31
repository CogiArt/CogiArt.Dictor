// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The sign-out button of the shell with the real sign-out of CogiArt.Common and a server that never answers.
 */
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { KcSectionJumpService } from '@cogiart/common/frame';
import { TranslateService } from '@ngx-translate/core';

import { OrderOverviewStore } from '../../../application/orders/order-overview.store';
import { SessionService } from '../../../application/session/session.service';
import { ShellSignOutHostService } from '../../../application/session/shell-sign-out-host.service';
import { speechTesting } from '../../../testing/speech.testing';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { ToastService } from '../../toast/toast.service';
import { ShellComponent } from './shell.component';

const WAIT_MS = 5000;

describe('ShellComponent sign-out without an answer', () => {
  const toast = { showError: vi.fn() };
  const overview = { refresh: vi.fn(), orders: () => null, ordersErrorKey: () => null };

  afterEach(() => vi.useRealTimers());

  it('says after five seconds that the sign-out failed and frees the button', async () => {
    TestBed.configureTestingModule({
      imports: [ShellComponent],
      providers: [
        provideRouter([]),
        speechTesting(),
        provideHttpClient(),
        provideHttpClientTesting(),
        englishTranslation(),
        { provide: ToastService, useValue: toast },
        { provide: KcSectionJumpService, useValue: { start: vi.fn() } },
        { provide: OrderOverviewStore, useValue: overview },
      ],
    });
    useEnglish();
    const session = TestBed.inject(SessionService);
    session.state.set('SignedIn');
    TestBed.inject(ShellSignOutHostService).start();
    const fixture = TestBed.createComponent(ShellComponent);
    fixture.detectChanges();
    const button = (): HTMLButtonElement => (fixture.nativeElement as HTMLElement).querySelector('.kc-frame-sign-out')!;
    const passes = async (ms: number): Promise<void> => {
      await vi.advanceTimersByTimeAsync(ms);
      fixture.detectChanges();
    };

    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'setInterval', 'clearInterval'] });
    button().click();
    await passes(0);
    const logout = TestBed.inject(HttpTestingController).expectOne('/api/session/logout');
    await passes(WAIT_MS - 1);
    expect(toast.showError).not.toHaveBeenCalled();
    expect(button().disabled).toBe(true);
    await passes(1);

    expect(toast.showError).toHaveBeenCalledExactlyOnceWith(TestBed.inject(TranslateService).instant('header.sign-out-failed'));
    expect(button().disabled).toBe(false);
    expect(logout.cancelled).toBe(false);
    expect(session.state()).toBe('SignedIn');
  });
});
