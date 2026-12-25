// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { KcUnsavedInputService } from '@cogiart/common/core';
import { SpeechOutputController } from '@cogiart/common/speech';
import { of, throwError } from 'rxjs';
import { OrderPostingService } from '../../../application/orders/order-posting.service';
import { OrdersService } from '../../../application/orders/orders.service';
import { WritingModelService } from '../../../application/settings/writing-model.service';
import { speechTesting } from '../../../testing/speech.testing';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { NewOrderComponent } from './new-order.component';

const ORDER = { text: 'Mach mir eine Offerte', verbatim: false, templateKey: null, files: [] as File[] };

describe('NewOrderComponent', () => {
  let fixture: ComponentFixture<NewOrderComponent>;
  const orders = { templates: vi.fn() };
  const posting = { post: vi.fn() };
  const llm = { get: vi.fn() };
  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const create = async (): Promise<void> => {
    fixture = TestBed.createComponent(NewOrderComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  beforeEach(() => {
    vi.clearAllMocks();
    orders.templates.mockReturnValue(of([]));
    llm.get.mockReturnValue(of({ configured: true, modelName: 'deepseek-chat', local: false }));
    TestBed.configureTestingModule({
      imports: [NewOrderComponent],
      providers: [
        provideRouter([]),
        englishTranslation(),
        ...speechTesting(),
        { provide: OrdersService, useValue: orders },
        { provide: OrderPostingService, useValue: posting },
        { provide: WritingModelService, useValue: llm },
      ],
    });
    useEnglish();
  });

  afterEach(() => TestBed.resetTestingModule());

  it('offers the input and names where the text goes', async () => {
    await create();

    expect(element().querySelector('app-order-input')).not.toBeNull();
    expect(element().querySelector('#window-privacy')?.textContent).toContain('deepseek-chat');
    expect(element().querySelector('#window-privacy-speech')).not.toBeNull();
  });

  it('counts attached files without a text as unsaved, so neither a new version nor another app takes them away', async () => {
    await create();
    const unsaved = TestBed.inject(KcUnsavedInputService);
    expect(unsaved.state()).toBeNull();

    fixture.componentInstance.files.set([new File(['x'], 'alt.pdf')]);
    expect(unsaved.state()).toBe('input');

    fixture.componentInstance.files.set([]);
    expect(unsaved.state()).toBeNull();
  });

  it('posts the order, reads the question of Dictor and opens the conversation', async () => {
    posting.post.mockReturnValue(of({ orderId: 'o1', state: 'AwaitingAnswer', round: 1, question: 'An wen?', draft: null, attachments: [] }));
    await create();
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const answer = vi.spyOn(TestBed.inject(SpeechOutputController), 'answer');

    fixture.componentInstance.submit(ORDER);

    expect(posting.post).toHaveBeenCalledWith(ORDER);
    expect(answer.mock.calls.map(([event]) => event)).toEqual([{ kind: 'begin' }, { kind: 'text', text: 'An wen?' }, { kind: 'end' }]);
    expect(fixture.componentInstance.text()).toBe('');
    expect(navigate).toHaveBeenCalledWith(['/w'], { queryParams: { order: 'o1' } });
  });

  it('keeps the typed text and names the refusal when the order is not accepted', async () => {
    posting.post.mockReturnValue(throwError(() => new Error('refused')));
    await create();
    fixture.componentInstance.text.set('Mach mir eine Offerte');

    fixture.componentInstance.submit(ORDER);
    fixture.detectChanges();

    expect(fixture.componentInstance.text()).toBe('Mach mir eine Offerte');
    expect(element().querySelector('[role="alert"]')?.textContent?.trim()).not.toBe('');
  });
});
