// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { KcSectionJumpService } from '@cogiart/common/frame';
import { Subject, throwError } from 'rxjs';
import { OrderOverviewStore } from '../../../application/orders/order-overview.store';
import { SessionService } from '../../../application/session/session.service';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { ToastService } from '../../toast/toast.service';
import { ShellComponent } from './shell.component';

describe('ShellComponent', () => {
  let fixture: ComponentFixture<ShellComponent>;
  const session = { logout: vi.fn() };
  const toast = { showError: vi.fn() };
  const jumps = { start: vi.fn() };
  const overview = { refresh: vi.fn(), orders: () => null, ordersErrorKey: () => null };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const query = <T extends HTMLElement = HTMLElement>(selector: string): T | null => element().querySelector<T>(selector);
  const signOut = (): void => query<HTMLButtonElement>('.kc-frame-sign-out')!.click();

  beforeEach(async () => {
    vi.clearAllMocks();
    TestBed.configureTestingModule({
      imports: [ShellComponent],
      providers: [
        provideRouter([]),
        englishTranslation(),
        { provide: SessionService, useValue: session },
        { provide: ToastService, useValue: toast },
        { provide: KcSectionJumpService, useValue: jumps },
        { provide: OrderOverviewStore, useValue: overview },
      ],
    });
    useEnglish();
    fixture = TestBed.createComponent(ShellComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  afterEach(() => TestBed.resetTestingModule());

  it('lists drafts, filed letters and help above profile and settings', () => {
    const links = [...element().querySelectorAll('.kc-frame-nav a')].map((link) => [link.getAttribute('href'), link.getAttribute('aria-label')]);

    expect(links).toEqual([
      ['/drafts', 'Drafts'],
      ['/filed', 'Filed'],
      ['/help', 'Help'],
      ['/profile', 'Profile'],
      ['/settings', 'Settings'],
    ]);
  });

  it('wears the writing role, links the logo to the start page and has search, filter and bell', () => {
    expect(query('.kc-frame.kc-bar-role-write')).not.toBeNull();
    expect(query('a.kc-frame-logo')?.getAttribute('aria-label')).toBe('Dictor: start page');
    expect(query('a.kc-frame-logo')?.getAttribute('href')).toBe('/drafts');
    expect(query('.kc-frame-bell')).not.toBeNull();
    expect(query('.kc-frame-search')).not.toBeNull();
    expect(query('.kc-frame-filter')).not.toBeNull();
  });

  it('loads the orders at the start and again when the window gets the focus', () => {
    expect(overview.refresh).toHaveBeenCalled();
    overview.refresh.mockClear();

    window.dispatchEvent(new Event('focus'));

    expect(overview.refresh).toHaveBeenCalledOnce();
  });

  it('puts the legal links into the footer', () => {
    const links = [...element().querySelectorAll('.kc-frame-footer a')].map((link) => link.textContent?.trim());

    expect(links).toEqual(['Legal notice', 'Privacy policy', 'Source code (AGPL-3.0)']);
  });

  it('opens the sign-in page after a confirmed sign-out and signs out only once at a time', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const answer = new Subject<void>();
    session.logout.mockReturnValue(answer);

    signOut();
    fixture.detectChanges();
    expect(query<HTMLButtonElement>('.kc-frame-sign-out')?.disabled).toBe(true);
    signOut();
    answer.next();
    answer.complete();

    expect(session.logout).toHaveBeenCalledTimes(1);
    expect(navigate).toHaveBeenCalledWith('/login');
  });

  it('listens for the jumps of the client shell', () => {
    expect(jumps.start).toHaveBeenCalled();
  });

  it('says when the sign-out failed', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    session.logout.mockReturnValue(throwError(() => new Error('down')));

    signOut();

    expect(toast.showError).toHaveBeenCalledTimes(1);
    expect(navigate).not.toHaveBeenCalled();
  });
});
