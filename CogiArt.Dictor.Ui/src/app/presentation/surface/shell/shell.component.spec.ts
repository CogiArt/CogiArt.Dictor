// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { By } from '@angular/platform-browser';
import { KcAppFrameComponent, KcSectionJumpService } from '@cogiart/common/frame';

import { OrderOverviewStore } from '../../../application/orders/order-overview.store';
import { KcShellSignOutService } from '@cogiart/common/auth';
import { SessionService } from '../../../application/session/session.service';
import { BackgroundRequestsService } from '../../../application/shared/background-requests.service';
import { speechTesting } from '../../../testing/speech.testing';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { ToastService } from '../../toast/toast.service';
import { ShellComponent } from './shell.component';

describe('ShellComponent', () => {
  let fixture: ComponentFixture<ShellComponent>;
  const commonSignOut = { signOut: vi.fn<() => Promise<boolean>>(), holding: () => false, keptSignedOut: () => false };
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
        speechTesting(),
        provideHttpClient(),
        provideHttpClientTesting(),
        englishTranslation(),
        { provide: KcShellSignOutService, useValue: commonSignOut },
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

  it('lists drafts and filed letters above profile and settings', () => {
    const links = [...element().querySelectorAll('.kc-frame-nav a')].map((link) => [link.getAttribute('href'), link.getAttribute('aria-label')]);

    expect(links).toEqual([
      ['/drafts', 'Drafts'],
      ['/filed', 'Filed'],
      ['/profile', 'Profile'],
      ['/settings', 'Settings'],
    ]);
  });

  it('wears the writing role, links the logo to the start page and has search, filter and bell', () => {
    expect(query('.kc-frame.kc-bar-role-write')).not.toBeNull();
    expect(query('a.kc-frame-logo')?.getAttribute('aria-label')).toBe('Dictor: start page');
    expect(query('a.kc-frame-logo')?.getAttribute('href')).toBe('/overview');
    expect(query('.kc-frame-bell')).not.toBeNull();
    expect(query('.kc-frame-search')).not.toBeNull();
    expect(query('.kc-frame-filter')).not.toBeNull();
  });

  it('shows the open security notices above every page', async () => {
    TestBed.inject(HttpTestingController)
      .expectOne('/api/session/notices')
      .flush({ notices: [{ id: 'a1', kind: 'AiAddressChanged', name: 'Example AI', occurredUtc: '2026-12-18T09:00:00Z' }], further: 0, oldestUtc: null });
    await fixture.whenStable();
    fixture.detectChanges();

    expect(query('kc-owner-notices + router-outlet')).not.toBeNull();
    expect(element().querySelectorAll('kc-owner-notices li').length).toBe(1);
  });

  it('loads the orders at the start and again when the window gets the focus', () => {
    expect(overview.refresh).toHaveBeenCalled();
    overview.refresh.mockClear();

    window.dispatchEvent(new Event('focus'));

    expect(overview.refresh).toHaveBeenCalledOnce();
  });

  it('names its settings sections to the frame for the house, where the shared pages live then', () => {
    const frame = fixture.debugElement.query(By.directive(KcAppFrameComponent)).componentInstance as KcAppFrameComponent;

    expect(frame.sharedInHouse()).toBe(true);
    expect(frame.pages().map((page) => `${page.id}: ${page.symbol}`)).toEqual(['drafts: notes', 'filed: tray']);
    expect(frame.settingsSections().map((section) => `${section.label}: ${section.path}#${section.fragment}`)).toEqual([
      'AI models: /settings#settings-ai',
      'External AI tools (MCP): /settings#settings-mcp',
      'Speech: /settings#settings-speech',
      'My details: /profile#profile-sender-card',
      'Sign-in and security: /profile#settings-security',
    ]);
  });

  it('puts the legal links into the footer', () => {
    const links = [...element().querySelectorAll('.kc-frame-footer a')].map((link) => link.textContent?.trim());

    expect(links).toEqual(['Legal notice', 'Privacy policy', 'Source code (AGPL-3.0)']);
  });

  it('signs out through the common sign-out and only once at a time', async () => {
    let confirm!: (done: boolean) => void;
    commonSignOut.signOut.mockReturnValue(new Promise((resolve) => (confirm = resolve)));

    signOut();
    fixture.detectChanges();
    expect(query<HTMLButtonElement>('.kc-frame-sign-out')?.disabled).toBe(true);
    signOut();
    confirm(true);
    await fixture.whenStable();

    expect(commonSignOut.signOut).toHaveBeenCalledTimes(1);
    expect(toast.showError).not.toHaveBeenCalled();
  });

  it('loads the lists again on focus as background work', () => {
    let marked = false;
    overview.refresh.mockImplementationOnce(() => (marked = TestBed.inject(BackgroundRequestsService).active));

    window.dispatchEvent(new Event('focus'));

    expect(marked).toBe(true);
  });

  it.each([
    ['nothing in a normal session', {}, undefined],
    ['nothing in a normal session of the house', { signedInVia: 'Source', signInAtHouse: true }, undefined],
    [
      'the recovery code in a session opened with one',
      { signedInVia: 'Password', recoveryRestricted: true },
      'This session is restricted: you signed in with a recovery code.',
    ],
    [
      'the recovery code in a session of the house opened with one',
      { signedInVia: 'Source', signInAtHouse: true, recoveryRestricted: true },
      'This session is restricted: you signed in with a recovery code.',
    ],
    [
      'the emergency link in a session opened with one',
      { signedInVia: 'EmergencyLink', signInAtHouse: true, recoveryRestricted: true },
      'This session is restricted: you opened the app with an emergency link.',
    ],
  ])('names above the page %s', async (_case, says, expected) => {
    TestBed.inject(SessionService).refresh().subscribe();
    TestBed.inject(HttpTestingController)
      .expectOne('/api/session')
      .flush({
        state: 'SignedIn', passwordMinLength: 12, passwordMaxLength: 128, setupCodeRequired: false, secondFactorRequired: false,
        passkeysEnabled: false, serverMode: false, ...says,
      });
    fixture.detectChanges();
    await fixture.whenStable();

    expect(query('.kc-frame-main .kc-frame-restricted')?.textContent?.trim()).toBe(expected);
  });

  it('listens for the jumps of the client shell', () => {
    expect(jumps.start).toHaveBeenCalled();
  });

  it('says when the sign-out failed', async () => {
    commonSignOut.signOut.mockResolvedValue(false);

    signOut();
    await new Promise((resolve) => setTimeout(resolve));

    expect(toast.showError).toHaveBeenCalledTimes(1);
  });
  it('floats the input bar in the bar dock over every page, the one input, and leaves room for it', () => {
    expect(element().querySelectorAll('app-bar')).toHaveLength(1);
    expect(query('kc-bar-dock app-bar kc-bar')).not.toBeNull();
    expect(query('.kc-bar-grip')).not.toBeNull();
    expect(query('.kc-bar-fold')).not.toBeNull();
  });
});
