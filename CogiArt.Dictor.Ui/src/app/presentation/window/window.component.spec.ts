// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { ShellFoldService } from '../../application/shell/shell-fold.service';
import { SpeechOutputController } from '@cogiart/common/speech';
import { of, Subject } from 'rxjs';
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
import { DockedBarService } from '../../application/bar/docked-bar.service';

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

  it('has a page title with the command for a new order and no header of its own', async () => {
    await create();

    expect(query('kc-page-title .page-title')?.textContent?.trim()).toBe('New order');
    expect(query('kc-page-title #window-new')).not.toBeNull();
    expect(query('header')).toBeNull();
  });

  it('has no input of its own, in a browser or a shell window, and keeps the privacy lines', async () => {
    await create();

    expect(query('textarea, input')).toBeNull();
    expect(query('#window-privacy')).not.toBeNull();
    expect(query('#window-privacy-speech')).not.toBeNull();
  });

  it('follows the order the bar of this document sent and reloads it for its next message', async () => {
    await create();
    const bar = TestBed.inject(DockedBarService);

    bar.reportAccepted(questionTurn);
    await settle();
    expect(query('#window-conversation')?.textContent).toContain('An wen geht die Offerte?');
    expect(TestBed.inject(Router).url).toBe('/?order=o1');
    orders.get.mockClear();

    bar.reportAccepted({ ...questionTurn, round: 2, attachments: [{ id: 'a', fileName: 'x.pdf', truncated: true }] as unknown as OrderTurn['attachments'] });
    await settle();

    expect(orders.get).toHaveBeenCalledWith('o1');
    expect(query('#window-truncated')).not.toBeNull();
  });

  it('tells the docked bar which order it shows, and on "new" to let it go and take the cursor', async () => {
    const focusRequested = vi.fn();
    TestBed.inject(DockedBarService).focusRequested.subscribe(focusRequested);
    const startNew = vi.spyOn(TestBed.inject(ConversationChannelService), 'startNew');
    await create();
    const shown = TestBed.inject(OrderFocusService).shownHere;

    elsewhere.next('o1');
    await settle();
    expect(shown()).toEqual({ orderId: 'o1' });
    query('#window-new')?.click();
    await settle();

    expect(shown()).toEqual({ orderId: null });
    expect(startNew).toHaveBeenCalledOnce();
    expect(focusRequested).toHaveBeenCalledOnce();
  });

  it('reports an order opened from outside to the bar', async () => {
    const focus = vi.spyOn(TestBed.inject(OrderFocusService), 'focus');
    await create();

    await TestBed.inject(Router).navigate([], { queryParams: { order: 'o1' } });
    await settle();

    expect(focus).toHaveBeenCalledExactlyOnceWith('o1');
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
