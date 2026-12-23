// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Two questions are open and the owner opens one of them in the main window of the client shell: the next input of the bar (its
 * own window, here with its own end of the channel 'dictor') belongs to that order, and the bar says so.
 */
import { Type } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { AudioCaptureService } from '@cogiart/common/speech/media/audio-capture.service';
import { of, Subject } from 'rxjs';
import { OrderFocusService } from './application/orders/order-focus.service';
import { OrderPostingService } from './application/orders/order-posting.service';
import { OrdersService } from './application/orders/orders.service';
import { ConversationChannelService } from './application/panel/conversation-channel.service';
import { SessionService } from './application/session/session.service';
import { WritingModelService } from './application/settings/writing-model.service';
import { ShellFoldService } from './application/shell/shell-fold.service';
import { ShellSignalService } from './application/shell/shell-signal.service';
import { SpeechSettingsOpenerService } from './application/speech/speech-settings-opener.service';
import { OrderDetail } from './domain/models/orders/order-detail.interface';
import { OrderBroadcastChannel } from './infrastructure/broadcast/order-broadcast.channel';
import { DataOrdersService } from './infrastructure/api/data-orders.service';
import { BarComponent } from './presentation/bar/bar.component';
import { WindowComponent } from './presentation/window/window.component';
import { fakeAudioCapture } from './testing/fake-audio-capture.testing';
import { speechTesting } from './testing/speech.testing';
import { englishTranslation, useEnglish } from './testing/translation.testing';

const DELIVERY_MS = 30;

const questionOf = (id: string, subject: string): OrderDetail => ({
  id,
  createdUtc: '2026-12-17T08:00:00Z',
  subject,
  templateKey: '',
  verbatim: false,
  state: 'AwaitingAnswer',
  currentRound: 1,
  messages: [],
  drafts: [],
});

describe('two open questions', () => {
  const details: Record<string, OrderDetail> = { o1: questionOf('o1', 'Magazine'), o2: questionOf('o2', 'Garden offer') };
  const api = { createOrder: vi.fn(), revise: vi.fn() };
  let bar: ComponentFixture<BarComponent>;
  let opened = convertToParamMap({});

  const delivered = async (fixture: ComponentFixture<unknown>): Promise<void> => {
    await new Promise((resolve) => setTimeout(resolve, DELIVERY_MS));
    await fixture.whenStable();
    fixture.detectChanges();
  };

  const create = async <T>(component: Type<T>): Promise<ComponentFixture<T>> => {
    const fixture = TestBed.createComponent(component);
    fixture.detectChanges();
    await delivered(fixture);
    return fixture;
  };

  const text = (): string => (bar.nativeElement as HTMLElement).textContent ?? '';

  const openInMainWindow = async (orderId: string): Promise<ComponentFixture<WindowComponent>> => {
    opened = convertToParamMap({ order: orderId });
    const main = await create(WindowComponent);
    await delivered(bar);
    return main;
  };

  beforeEach(() => {
    vi.clearAllMocks();
    localStorage.clear();
    api.createOrder.mockReturnValue(of({ orderId: 'o2', state: 'AwaitingAnswer', round: 1, question: 'Which day?', draft: null, attachments: [] }));
    api.revise.mockImplementation((orderId: string) =>
      of({ orderId, state: 'AwaitingAnswer', round: 2, question: 'And?', draft: null, attachments: [] }),
    );
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        englishTranslation(),
        ...speechTesting(),
        { provide: AudioCaptureService, useValue: fakeAudioCapture() },
        { provide: DataOrdersService, useValue: api },
        { provide: OrdersService, useValue: { templates: () => of([]), list: () => of([]), get: (id: string) => of(details[id]) } },
        { provide: SessionService, useValue: { state: () => 'SignedIn', checkFailed: () => false, refresh: () => of('SignedIn') } },
        { provide: WritingModelService, useValue: { get: () => of({ configured: true, modelName: 'm', local: false }) } },
        {
          provide: ShellSignalService,
          useValue: { inShellWindow: () => true, readyIfInShell: vi.fn(), sent: vi.fn(), dragIfInShell: vi.fn() },
        },
        { provide: SpeechSettingsOpenerService, useValue: { open: vi.fn() } },
        { provide: ShellFoldService, useValue: { folded$: new Subject<void>() } },
      ],
    });
    TestBed.overrideComponent(BarComponent, {
      add: { providers: [OrderBroadcastChannel, OrderPostingService, ConversationChannelService, OrderFocusService] },
    });
    TestBed.overrideComponent(WindowComponent, {
      add: {
        providers: [
          { provide: ActivatedRoute, useFactory: () => ({ snapshot: { queryParamMap: opened }, queryParamMap: of(opened) }) },
        ],
      },
    });
    useEnglish();
  });

  afterEach(() => TestBed.resetTestingModule());

  const send = async (value: string): Promise<void> => {
    bar.componentInstance.submit({ text: value, verbatim: false, templateKey: null, files: [] });
    await delivered(bar);
  };

  it('gives the next input of the bar to the question the owner opened, and names it', async () => {
    bar = await create(BarComponent);
    await send('Offer for the garden');

    await openInMainWindow('o1');
    expect(field().placeholder).toBe('Answer to: Magazine');
    await send('On Friday');

    expect(api.revise).toHaveBeenCalledWith('o1', { text: 'On Friday' }, []);
  });

  const field = (): HTMLInputElement => (bar.nativeElement as HTMLElement).querySelector('#bar-field') as HTMLInputElement;

  const type = (value: string): void => {
    bar.componentInstance.text.set(value);
    bar.detectChanges();
  };

  const mainWindow = async (action: (focus: OrderFocusService) => void): Promise<void> => {
    action(TestBed.inject(OrderFocusService));
    await delivered(bar);
  };

  it('keeps a text already typed and shows where it goes now', async () => {
    bar = await create(BarComponent);
    await send('Offer for the garden');
    type('On Friday');

    await mainWindow((focus) => focus.focus('o1'));

    expect(field().value).toBe('On Friday');
    expect(text()).toContain('To: Magazine');
  });

  it('drops the binding on the way back to the drafts, and says that the typed text starts a new order', async () => {
    bar = await create(BarComponent);
    await mainWindow((focus) => focus.focus('o1'));
    type('On Friday');
    expect(text()).toContain('To: Magazine');

    await mainWindow((focus) => focus.release());

    expect(text()).not.toContain('Magazine');
    expect(text()).toContain('→ New order');
    await send('On Friday');
    expect(api.createOrder).toHaveBeenCalledOnce();
    expect(api.revise).not.toHaveBeenCalled();
  });

  it('keeps its own conversation when the main window shows the drafts without an order having been opened', async () => {
    bar = await create(BarComponent);
    await send('Offer for the garden');

    await mainWindow((focus) => focus.release());
    await send('On Friday');

    expect(api.revise).toHaveBeenCalledWith('o2', { text: 'On Friday' }, []);
  });

  it('turns to an order opened while it was still sending, once the turn is through', async () => {
    const turn = new Subject<unknown>();
    bar = await create(BarComponent);
    api.createOrder.mockReturnValue(turn);
    bar.componentInstance.submit({ text: 'Offer for the garden', verbatim: false, templateKey: null, files: [] });

    await mainWindow((focus) => focus.focus('o1'));
    turn.next({ orderId: 'o2', state: 'AwaitingAnswer', round: 1, question: 'Which day?', draft: null, attachments: [] });
    turn.complete();
    await delivered(bar);
    await send('On Friday');

    expect(api.revise).toHaveBeenCalledWith('o1', { text: 'On Friday' }, []);
  });
});
