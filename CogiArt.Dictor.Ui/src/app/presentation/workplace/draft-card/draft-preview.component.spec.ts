// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { KcReloadAfterUpdateService } from '@cogiart/common/reload';
import { TranslateModule } from '@ngx-translate/core';
import { DraftPreviewService } from '../../../application/drafts/draft-preview.service';
import { DraftPreviewComponent } from './draft-preview.component';

describe('DraftPreviewComponent', () => {
  const reload = { open: vi.fn() };

  const render = async (failure: Error): Promise<ComponentFixture<DraftPreviewComponent>> => {
    TestBed.configureTestingModule({
      imports: [DraftPreviewComponent, TranslateModule.forRoot()],
      providers: [
        { provide: DraftPreviewService, useValue: { open: () => Promise.reject(failure) } },
        { provide: KcReloadAfterUpdateService, useValue: reload },
        { provide: Router, useValue: { url: '/orders/o1' } },
      ],
    });
    const fixture = TestBed.createComponent(DraftPreviewComponent);
    fixture.componentRef.setInput('draftId', 'd1');
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture;
  };

  beforeEach(() => reload.open.mockClear());

  it('loads the page in full when pdf.js cannot be loaded after an update', async () => {
    const fixture = await render(new TypeError('Failed to fetch dynamically imported module: /chunk-pdf.js'));

    expect(reload.open).toHaveBeenCalledWith('/orders/o1');
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('draft.preview-failed');
  });

  it('only says so when the preview fails for another reason', async () => {
    const fixture = await render(new Error('Invalid PDF structure.'));

    expect(reload.open).not.toHaveBeenCalled();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('draft.preview-failed');
  });
});
