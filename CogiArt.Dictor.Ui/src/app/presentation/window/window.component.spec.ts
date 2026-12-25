// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { ShellFoldService } from '../../application/shell/shell-fold.service';
import { KcUnsavedInputService } from '@cogiart/common/core';
import { SpeechAnswerEvent, SpeechOutputController } from '@cogiart/common/speech';
import { of, Subject, throwError } from 'rxjs';
import { DraftsService } from '../../application/drafts/drafts.service';
import { OrderPostingService } from '../../application/orders/order-posting.service';
import { OrdersService } from '../../application/orders/orders.service';
import { WritingModelService } from '../../application/settings/writing-model.service';
import { OrderDetail } from '../../domain/models/orders/order-detail.interface';
import { OrderTurn } from '../../domain/models/orders/order-turn.interface';
import { WritingModel } from '../../domain/models/settings/writing-model.interface';
import { speechTesting } from '../../testing/speech.testing';
import { englishTranslation, useEnglish } from '../../testing/translation.testing';
import { ShellSignalService } from '../../application/shell/shell-signal.service';
import { WindowComponent } from './window.component';
import { OrderFocusService } from '../../application/orders/order-focus.service';
import { ConversationChannelService } from '../../application/panel/conversation-channel.service';
import { OrderChangesService } from '../../application/orders/order-changes.service';

const ORDER: { text: string; verbatim: boolean; templateKey: null; files: File[] } = {
  text: 'Mach mir eine Offerte',
  verbatim: false,
  templateKey: null,
  files: [],
};

const settingsOf = (changes: Partial<WritingModel> = {}): WritingModel => ({
  configured: true,
  modelName: 'deepseek-chat',
  local: false,
  ...changes,
});

const questionOrder: OrderDetail = {
  id: 'o1',
  createdUtc: '2026-12-17T08:00:00Z',
  subject: 'Offerte',
  templateKey: '',
  verbatim: false,
  state: 'AwaitingAnswer',
  currentRound: 1,
  messages: [
    { round: 1, author: 'Owner', text: 'Mach mir eine Offerte', createdUtc: '2026-12-17T08:00:00Z', attachments: [], viaTool: null },
    { round: 1, author: 'Dictor', text: 'An wen geht die Offerte?', createdUtc: '2026-12-17T08:00:01Z', attachments: [], viaTool: null },
  ],
  drafts: [],
};

const questionTurn: OrderTurn = { orderId: 'o1', state: 'AwaitingAnswer', round: 1, question: 'An wen geht die Offerte?', draft: null, attachments: [] };

describe('WindowComponent', () => {
  let fixture: ComponentFixture<WindowComponent>;
  let settings: WritingModel;
  let elsewhere: Subject<string>;
  let folded: Subject<void>;
  let hosted: boolean;
  const shell = { inShellWindow: () => hosted, openMicPrivacy: vi.fn() };
  const orders = { templates: vi.fn(), get: vi.fn(), list: vi.fn() };
  const posting = { post: vi.fn(), revise: vi.fn(), touchedElsewhere: of<string>() };
  const llm = { get: vi.fn() };
  const drafts = { get: vi.fn() };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const query = (selector: string): HTMLElement | null => element().querySelector(selector);

  const create = async (): Promise<void> => {
    llm.get.mockImplementation(() => of(settings));
    fixture = TestBed.createComponent(WindowComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  const settle = async (): Promise<void> => {
    await fixture.whenStable();
    fixture.detectChanges();
  };

  beforeEach(() => {
    folded = new Subject<void>();
    hosted = false;
    vi.clearAllMocks();
    settings = settingsOf();
    elsewhere = new Subject<string>();
    posting.touchedElsewhere = elsewhere.asObservable();
    orders.list.mockReturnValue(of([]));
    orders.templates.mockReturnValue(of([]));
    orders.get.mockReturnValue(of(questionOrder));
    TestBed.configureTestingModule({
      imports: [WindowComponent],
      providers: [
        provideRouter([]),
        englishTranslation(),
        ...speechTesting(),
        { provide: OrdersService, useValue: orders },
        { provide: OrderPostingService, useValue: posting },
        { provide: WritingModelService, useValue: llm },
        { provide: ShellFoldService, useValue: { folded$: folded } },
        { provide: DraftsService, useValue: drafts },
        { provide: ShellSignalService, useValue: shell },
      ],
    });
    useEnglish();
  });

  afterEach(() => TestBed.resetTestingModule());

  it('counts attached files without a text as unsaved, so neither a new version nor another app takes them away', async () => {
    await create();
    const unsaved = TestBed.inject(KcUnsavedInputService);
    expect(unsaved.state()).toBeNull();

    fixture.componentInstance.files.set([new File(['x'], 'alt.pdf')]);
    expect(unsaved.state()).toBe('input');

    fixture.componentInstance.files.set([]);
    expect(unsaved.state()).toBeNull();
  });

  it('has a page title with the command for a new order and no header of its own', async () => {
    await create();

    expect(query('kc-page-title .page-title')?.textContent?.trim()).toBe('New order');
    expect(query('kc-page-title #window-new')).not.toBeNull();
    expect(query('header')).toBeNull();
    expect(query('app-order-input')).not.toBeNull();
  });

  it('has no input of its own in a shell window, where the bar is the input, and keeps the privacy lines', async () => {
    hosted = true;
    await create();

    expect(query('app-order-input')).toBeNull();
    expect(query('#window-privacy')).not.toBeNull();
    expect(query('#window-privacy-speech')).not.toBeNull();
  });

  it('posts a new order, shows the question of Dictor and keeps the order in the address', async () => {
    posting.post.mockReturnValue(of(questionTurn));
    await create();

    fixture.componentInstance.submit({ text: 'Mach mir eine Offerte', verbatim: false, templateKey: null, files: [] });
    await settle();

    expect(posting.post).toHaveBeenCalledWith({ text: 'Mach mir eine Offerte', verbatim: false, templateKey: null, files: [] });
    expect(orders.get).toHaveBeenCalledWith('o1');
    expect(query('#window-conversation')?.textContent).toContain('An wen geht die Offerte?');
    expect(fixture.componentInstance.text()).toBe('');
    expect(TestBed.inject(Router).url).toBe('/?order=o1');
  });

  it('tells the lists of this window after every accepted text, so the bell is not left behind', async () => {
    posting.post.mockReturnValue(of(questionTurn));
    posting.revise.mockReturnValue(of({ ...questionTurn, state: 'Open', round: 2 }));
    await create();
    const changed = vi.fn();
    TestBed.inject(OrderChangesService).changed.subscribe(changed);
    fixture.componentInstance.submit(ORDER);
    await settle();

    fixture.componentInstance.submit({ ...ORDER, text: 'An die Muster AG' });
    await settle();

    expect(changed).toHaveBeenCalledTimes(2);
  });

  it('reports an order opened from outside to the bar, and drops the order of the bar on "new"', async () => {
    const focus = vi.spyOn(TestBed.inject(OrderFocusService), 'focus');
    const startNew = vi.spyOn(TestBed.inject(ConversationChannelService), 'startNew');
    await create();

    await TestBed.inject(Router).navigate([], { queryParams: { order: 'o1' } });
    await settle();
    fixture.componentInstance.startNew();

    expect(focus).toHaveBeenCalledExactlyOnceWith('o1');
    expect(startNew).toHaveBeenCalledOnce();
  });

  it('sends the next text of an open order as its next message', async () => {
    posting.post.mockReturnValue(of(questionTurn));
    posting.revise.mockReturnValue(of({ ...questionTurn, state: 'Open', round: 2 }));
    await create();
    fixture.componentInstance.submit({ text: 'Mach mir eine Offerte', verbatim: false, templateKey: null, files: [] });
    await settle();

    fixture.componentInstance.submit({ text: 'An die Muster AG', verbatim: false, templateKey: null, files: [] });
    await settle();

    expect(posting.revise).toHaveBeenCalledWith('o1', 'An die Muster AG', [], false);
    expect(posting.post).toHaveBeenCalledTimes(1);
  });

  it('asks once before a revision sends values typed in for placeholders to the model, then sends the same text with the consent', async () => {
    posting.post.mockReturnValue(of(questionTurn));
    await create();
    fixture.componentInstance.submit(ORDER);
    await settle();
    posting.revise.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'insertedValuesConfirm' } })));
    posting.revise.mockReturnValueOnce(of({ ...questionTurn, state: 'Open', round: 2 }));

    fixture.componentInstance.submit({ ...ORDER, text: 'Kürzer bitte' });
    await settle();

    expect(query('#inserted-values-question')?.textContent).toContain('go to the AI model');
    expect(query('#window-error')?.textContent?.trim()).toBe('');
    query('#inserted-values-confirm')?.click();
    await settle();

    expect(posting.revise).toHaveBeenNthCalledWith(1, 'o1', 'Kürzer bitte', [], false);
    expect(posting.revise).toHaveBeenNthCalledWith(2, 'o1', 'Kürzer bitte', [], true);
    expect(query('#inserted-values-question')).toBeNull();
  });

  it('drops the revision when the owner cancels the question about inserted values', async () => {
    posting.post.mockReturnValue(of(questionTurn));
    await create();
    fixture.componentInstance.submit(ORDER);
    await settle();
    posting.revise.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'insertedValuesConfirm' } })));
    fixture.componentInstance.submit({ ...ORDER, text: 'Kürzer bitte' });
    await settle();

    query('#inserted-values-cancel')?.click();
    await settle();

    expect(posting.revise).toHaveBeenCalledTimes(1);
    expect(query('#inserted-values-question')).toBeNull();
  });

  it('drops the pending question about inserted values when another order is opened', async () => {
    posting.post.mockReturnValue(of(questionTurn));
    await create();
    fixture.componentInstance.submit(ORDER);
    await settle();
    posting.revise.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'insertedValuesConfirm' } })));
    fixture.componentInstance.submit({ ...ORDER, text: 'Kürzer bitte' });
    await settle();
    orders.get.mockReturnValue(of({ ...questionOrder, id: 'o2' }));

    elsewhere.next('o2');
    await settle();
    fixture.componentInstance.confirmInsertedValues();

    expect(query('#inserted-values-question')).toBeNull();
    expect(posting.revise).toHaveBeenCalledTimes(1);
  });

  it('opens an order created in another window', async () => {
    await create();

    elsewhere.next('o1');
    await settle();

    expect(orders.get).toHaveBeenCalledWith('o1');
    expect(query('#window-conversation')?.textContent).toContain('Mach mir eine Offerte');
  });

  it('reloads the shown order when another window continued it', async () => {
    await create();
    elsewhere.next('o1');
    await settle();
    orders.get.mockClear();

    elsewhere.next('o1');
    await settle();

    expect(orders.get).toHaveBeenCalledWith('o1');
  });

  it('opens the newest order that is not released when it starts without an order', async () => {
    orders.list.mockReturnValue(
      of([
        { id: 'o5', createdUtc: '', subject: '', verbatim: false, state: 'Released', currentRound: 1, latestDraft: null },
        { id: 'o1', createdUtc: '', subject: '', verbatim: false, state: 'AwaitingAnswer', currentRound: 1, latestDraft: null },
      ]),
    );
    await create();
    await settle();

    expect(orders.get).toHaveBeenCalledWith('o1');
    expect(query('#window-conversation')?.textContent).toContain('An wen geht die Offerte?');
  });

  it('greets when every order is released', async () => {
    orders.list.mockReturnValue(
      of([{ id: 'o5', createdUtc: '', subject: '', verbatim: false, state: 'Released', currentRound: 1, latestDraft: null }]),
    );
    await create();

    expect(orders.get).not.toHaveBeenCalled();
    expect(query('#window-hello')).not.toBeNull();
  });

  it('names the model the order goes to', async () => {
    await create();
    expect(query('#window-privacy')?.textContent).toContain('text of your attachments go to deepseek-chat');
  });

  it('says that a local model keeps the order on the PC', async () => {
    settings = settingsOf({ modelName: 'qwen3', local: true });
    await create();
    expect(query('#window-privacy')?.textContent).toContain('stay on your PC (qwen3)');
  });

  it('does not call a model in the own network local', async () => {
    settings = settingsOf({ modelName: 'qwen3', local: false });
    await create();
    expect(query('#window-privacy')?.textContent).toContain('go to qwen3');
  });

  it('puts the current body into the input when a verbatim order is revised', async () => {
    orders.get.mockReturnValue(of({ ...questionOrder, verbatim: true, state: 'Open' }));
    await create();
    elsewhere.next('o1');
    await settle();

    fixture.componentInstance.reviseDraft('# Notiz\n\nAlter Text');
    expect(fixture.componentInstance.text()).toBe('# Notiz\n\nAlter Text');
  });

  it('leaves the input empty when a model order is revised', async () => {
    orders.get.mockReturnValue(of({ ...questionOrder, state: 'Open' }));
    await create();
    elsewhere.next('o1');
    await settle();

    fixture.componentInstance.reviseDraft('Body');
    expect(fixture.componentInstance.text()).toBe('');
  });

  it('says that without a model the text is taken as written', async () => {
    settings = settingsOf({ configured: false, modelName: null });
    await create();
    expect(query('#window-privacy')?.textContent).toContain('No model set up');
    expect(query('#window-link-providers')?.getAttribute('href')).toBe('/settings#settings-app-link');
  });

  it('stops reading aloud when the shell folds it away', async () => {
    const stop = vi.spyOn(TestBed.inject(SpeechOutputController), 'stop');
    await create();
    stop.mockClear();

    folded.next();

    expect(stop).toHaveBeenCalledOnce();
  });

  describe('voice', () => {
    const spyOnVoice = () => {
      const voice = TestBed.inject(SpeechOutputController);
      return { prepare: vi.spyOn(voice, 'prepare'), answer: vi.spyOn(voice, 'answer') };
    };
    let spies: ReturnType<typeof spyOnVoice>;
    const spoken = (): SpeechAnswerEvent[] => spies.answer.mock.calls.map(([event]) => event);

    beforeEach(() => {
      spies = spyOnVoice();
    });

    it('prepares the voice when the text is sent and reads only the question of Dictor', async () => {
      posting.post.mockReturnValue(of(questionTurn));
      await create();

      fixture.componentInstance.submit(ORDER);
      await settle();

      expect(spies.prepare).toHaveBeenCalledTimes(1);
      expect(spoken()).toEqual([{ kind: 'begin' }, { kind: 'text', text: 'An wen geht die Offerte?' }, { kind: 'end' }]);
    });

    it('reads nothing when Dictor answers with a draft', async () => {
      posting.post.mockReturnValue(of({ ...questionTurn, state: 'Open', question: null }));
      await create();

      fixture.componentInstance.submit(ORDER);
      await settle();

      expect(spoken()).toEqual([{ kind: 'cancel' }]);
    });

    it('reads nothing when the order was refused', async () => {
      posting.post.mockReturnValue(throwError(() => new Error('refused')));
      await create();

      fixture.componentInstance.submit(ORDER);
      await settle();

      expect(spoken()).toEqual([{ kind: 'cancel' }]);
    });

    it('never reads the conversation when an order is opened', async () => {
      await create();
      elsewhere.next('o1');
      await settle();

      expect(spies.prepare).not.toHaveBeenCalled();
      expect(spies.answer).not.toHaveBeenCalled();
      expect(query('#window-voice-stop')).toBeNull();
    });
  });

  it('marks an owner message an external AI tool wrote with the label and the end of its key, and no other message', async () => {
    const [ownerMessage, dictorMessage] = questionOrder.messages;
    orders.get.mockReturnValue(
      of({
        ...questionOrder,
        messages: [{ ...ownerMessage, viaTool: { label: 'Claude Code', displaySuffix: 'abcd' } }, dictorMessage],
      }),
    );
    orders.list.mockReturnValue(
      of([{ id: 'o1', createdUtc: '', subject: '', verbatim: false, state: 'AwaitingAnswer', currentRound: 1, latestDraft: null, viaTool: null, pendingQuestion: null }]),
    );
    await create();
    await settle();

    const badges = [...element().querySelectorAll('#window-conversation app-via-tool-badge')];
    expect(badges).toHaveLength(1);
    expect(badges[0].textContent?.trim()).toBe('via Claude Code (…abcd)');
    expect(badges[0].closest('li')?.classList.contains('bubble-owner')).toBe(true);
  });

  it('shows no tool badge on messages the owner wrote himself', async () => {
    orders.list.mockReturnValue(
      of([{ id: 'o1', createdUtc: '', subject: '', verbatim: false, state: 'AwaitingAnswer', currentRound: 1, latestDraft: null, viaTool: null, pendingQuestion: null }]),
    );
    await create();
    await settle();

    expect(query('#window-conversation')).not.toBeNull();
    expect(query('#window-conversation app-via-tool-badge')).toBeNull();
  });
});
