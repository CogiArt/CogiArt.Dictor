// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Frame of every signed-in page on the shared app frame of CogiArt.Common (kc-app-frame, role write): the logo with Dictor's mouth
 * and the sign-out on top, the rail with drafts and filed letters above profile and settings, the open security notices and the page
 * in the main area and the footer with the legal links. The header carries search, filter and bell (see ShellHeaderFacade); the logo leads to the
 * start page. The orders and filed letters are loaded again on every page change and when the window gets the focus. The client shell can move this window to a section of settings or profile. Only a
 * confirmed sign-out opens the sign-in page (CogiArt.Common signs out every app of the client); a failed one says that the owner may
 * still be signed in, and a second click while one runs does nothing. In a plain browser the input bar floats in the bar dock over
 * every page, the one input of the page; the frame leaves room for it below the content.
 */
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterOutlet } from '@angular/router';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { filter, Observable } from 'rxjs';
import { KcOwnerNoticesComponent, KcShellSignOutService } from '@cogiart/common/auth';
import { KcLinkedPictureService } from '@cogiart/common/app-link';
import { KcBarDockComponent, KcBarDockContentDirective, KcBarRole } from '@cogiart/common/bar';
import { ShellSignalService } from '../../../application/shell/shell-signal.service';
import { BarComponent } from '../../bar/bar.component';
import { KcAppFrameComponent, KcElsewhereService, KcFrameLink, KcFramePage, KcSectionJumpService } from '@cogiart/common/frame';
import { BUILD_INFO_VALUE } from '../../../../build-info';
import { BackgroundRequestsService } from '../../../application/shared/background-requests.service';
import { OrderOverviewStore } from '../../../application/orders/order-overview.store';
import { AppPaths } from '../../../domain/constants/app-paths.constants';
import { SOURCE_CODE_URL } from '../../../domain/constants/source-code.constants';
import { toSourceCodeUrl } from '../../../domain/helpers/source-code-url.helper';
import { ToastService } from '../../toast/toast.service';
import { ShellHeaderFacade } from './shell-header.facade';
import { NAV_PAGES } from './nav-pages.constants';
import { FRAME_SETTINGS_SECTIONS } from './settings-sections.constants';
import { OrderSubjectPipe } from '../../shared/formats/order-subject.pipe';

const PRODUCT_NAME = 'Dictor';
const SIGN_OUT_ERROR_KEY = 'header.sign-out-failed';
const IMPRINT_KEY = 'footer.imprint';
const PRIVACY_KEY = 'footer.privacy';
const SOURCE_KEY = 'footer.source-code';
const TEXT_KEYS = [
  ...NAV_PAGES.map((page) => page.labelKey),
  ...FRAME_SETTINGS_SECTIONS.map((section) => section.labelKey),
  IMPRINT_KEY,
  PRIVACY_KEY,
  SOURCE_KEY,
];

@Component({
  selector: 'app-shell',
  imports: [OrderSubjectPipe, KcAppFrameComponent, KcBarDockComponent, KcBarDockContentDirective, BarComponent, KcOwnerNoticesComponent, RouterLink, RouterOutlet, TranslateModule],
  providers: [ShellHeaderFacade],
  templateUrl: './shell.component.html',
  host: {
    '(window:focus)': 'onFocus()',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ShellComponent {
  private readonly shellSignOut = inject(KcShellSignOutService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly background = inject(BackgroundRequestsService);
  private readonly translate = inject(TranslateService);
  private readonly texts = toSignal(this.translate.stream(TEXT_KEYS) as Observable<Record<string, string>>, {
    initialValue: {} as Record<string, string>,
  });

  readonly overview = inject(OrderOverviewStore);
  readonly header = inject(ShellHeaderFacade);
  readonly profilePicture = inject(KcLinkedPictureService).url;
  readonly role = KcBarRole.WRITE;
  /** In a shell window the client's bar is the input. */
  readonly hosted = inject(ShellSignalService).inShellWindow();
  readonly productName = PRODUCT_NAME;
  readonly startPath = `/${AppPaths.OVERVIEW}`;
  readonly signingOut = signal(false);
  readonly pages = computed<readonly KcFramePage[]>(() =>
    NAV_PAGES.map(({ id, path, labelKey, icon, symbol }) => ({ id, path, icon, symbol, label: this.texts()[labelKey] ?? '' })),
  );
  readonly settingsSections = computed(() =>
    FRAME_SETTINGS_SECTIONS.map(({ id, labelKey, path, fragment }) => ({ id, path, fragment, label: this.texts()[labelKey] ?? '' })),
  );
  readonly footerLinks = computed<readonly KcFrameLink[]>(() => [
    { id: 'imprint', label: this.texts()[IMPRINT_KEY] ?? '', path: `/${AppPaths.IMPRINT}` },
    { id: 'privacy', label: this.texts()[PRIVACY_KEY] ?? '', path: `/${AppPaths.PRIVACY}` },
    { id: 'source-code', label: this.texts()[SOURCE_KEY] ?? '', href: toSourceCodeUrl(SOURCE_CODE_URL, BUILD_INFO_VALUE) },
  ]);

  constructor() {
    inject(KcSectionJumpService).start();
    this.overview.refresh();
    this.router.events
      .pipe(
        filter((event) => event instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe(() => this.overview.refresh());
    inject(KcElsewhereService)
      .looks.pipe(takeUntilDestroyed())
      .subscribe(() => this.onFocus());
  }

  onFocus(): void {
    this.background.run(() => this.overview.refresh());
  }

  signOut(): void {
    if (this.signingOut()) return;
    this.signingOut.set(true);
    void this.shellSignOut.signOut().then((done) => {
      this.signingOut.set(false);
      if (!done) this.toast.showError(this.translate.instant(SIGN_OUT_ERROR_KEY));
    });
  }
}
