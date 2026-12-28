// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { KcNotifier, provideCogiArtCommon } from '@cogiart/common/core';
import { KC_SECTIONS_CONFIG } from '@cogiart/common/frame';
import { of } from 'rxjs';
import { routes } from '../../../app.routes';
import { DraftPreviewService } from '../../../application/drafts/draft-preview.service';
import { DraftsService } from '../../../application/drafts/drafts.service';
import { OrdersService } from '../../../application/orders/orders.service';
import { AppPaths, ORDER_ID_PARAMETER } from '../../../domain/constants/app-paths.constants';
import { DICTOR_APP_NAME, DICTOR_STORAGE_PREFIX } from '../../../domain/constants/cogiart-common.constants';
import { CORE_LANGUAGES } from '../../../domain/constants/ui-languages.constants';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { DraftCardComponent } from './draft-card.component';

const ORDER_PATH = `${AppPaths.ORDERS}/:${ORDER_ID_PARAMETER}`;
const BEGUN = 'A new text for the first letter.';

describe('leaving an order page with a begun revision', () => {
  const orderOf = (id: string) => ({
    id,
    verbatim: true,
    state: 'Open',
    drafts: [{ id: 'd1', round: 1 }],
    messages: [],
  });
  const draft = { id: 'd1', body: 'Old text', sha256: 'a'.repeat(64), format: 'Markdown', state: 'AwaitingRelease', placeholders: [] };
  const notifier: KcNotifier = { error: vi.fn() };
  const orderRoute = routes.flatMap((route) => route.children ?? []).find((route) => route.path === ORDER_PATH);

  let harness: RouterTestingHarness;
  let card: DraftCardComponent;

  const dialog = (): HTMLElement | null => document.body.querySelector('.modal');

  const settle = async (): Promise<void> => {
    await new Promise((resolve) => setTimeout(resolve));
    harness.detectChanges();
  };

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter(
          [{ path: ORDER_PATH, component: DraftCardComponent, canDeactivate: orderRoute?.canDeactivate ?? [] }],
          withComponentInputBinding(),
        ),
        provideCogiArtCommon({
          storagePrefix: DICTOR_STORAGE_PREFIX,
          appName: DICTOR_APP_NAME,
          supportedLanguages: CORE_LANGUAGES,
          notifier,
        }),
        englishTranslation(),
        { provide: KC_SECTIONS_CONFIG, useValue: {} },
        { provide: OrdersService, useValue: { get: (id: string) => of(orderOf(id)) } },
        { provide: DraftsService, useValue: { get: () => of(draft) } },
        { provide: DraftPreviewService, useValue: {} },
      ],
    });
    useEnglish();
    harness = await RouterTestingHarness.create();
    card = await harness.navigateByUrl('/orders/o1', DraftCardComponent);
    await settle();
    card.startRevision();
    card.revisionText.set(BEGUN);
    await settle();
  });

  afterEach(() => {
    TestBed.resetTestingModule();
    document.body.querySelectorAll('ngb-modal-window, ngb-modal-backdrop').forEach((node) => node.remove());
  });

  it('asks before another order replaces it, and stays when the answer is no', async () => {
    const router = TestBed.inject(Router);

    const navigation = router.navigateByUrl('/orders/o2');
    await settle();
    expect(dialog()?.textContent).toContain('Discard');
    dialog()!.querySelector<HTMLElement>('.btn-close, .cancel-btn, button')!.click();

    expect(await navigation).toBe(false);
    expect(router.url).toBe('/orders/o1');
    expect(card.revisionText()).toBe(BEGUN);
  });

  it('does not ask when nothing was changed', async () => {
    card.cancel();
    await settle();

    expect(await TestBed.inject(Router).navigateByUrl('/orders/o2')).toBe(true);
    expect(dialog()).toBeNull();
  });
});
