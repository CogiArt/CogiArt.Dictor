// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, Subject, throwError } from 'rxjs';
import { OrderPostingService } from '../../application/orders/order-posting.service';
import { OrdersService } from '../../application/orders/orders.service';
import { ConversationChannelService } from '../../application/panel/conversation-channel.service';
import { SessionService } from '../../application/session/session.service';
import { WritingModelService } from '../../application/settings/writing-model.service';
import { ShellSignalService } from '../../application/shell/shell-signal.service';
import { SpeechSettingsOpenerService } from '../../application/speech/speech-settings-opener.service';
import { OrderDetail } from '../../domain/models/orders/order-detail.interface';
import { OrderTurn } from '../../domain/models/orders/order-turn.interface';
import { SessionState } from '../../domain/models/session/session-state.type';
import { AudioCaptureService } from '@klacks/common/speech/media/audio-capture.service';
import { fakeAudioCapture } from '../../testing/fake-audio-capture.testing';
import { FakeSpeechApi, UNREADY_SPEECH } from '../../testing/fake-speech-api.testing';
import { speechTesting } from '../../testing/speech.testing';
import { englishTranslation, useEnglish } from '../../testing/translation.testing';
import { BarComponent } from './bar.component';

const questionTurn: OrderTurn = { orderId: 'o1', state: 'AwaitingAnswer', round: 1, question: 'An wen?', draft: null, attachments: [] };

const orderOf = (changes: Partial<OrderDetail> = {}): OrderDetail => ({
  id: 'o1',
  createdUtc: '2026-12-17T08:00:00Z',
  subject: 'Offerte',
  templateKey: '',
  verbatim: false,
  state: 'AwaitingAnswer',
  currentRound: 1,
  messages: [],
  drafts: [],
  ...changes,
});

describe('BarComponent', () => {
  let fixture: ComponentFixture<BarComponent>;
  let elsewhere: Subject<string>;
  let cleared: Subject<void>;
  let panelClosed: Subject<void>;
  let sessionAnswer: SessionState | null;
  const state = signal<SessionState | null>(null);
  const checkFailed = signal(false);
  const session = {
    state,
    checkFailed,
    refresh: vi.fn(() => {
      state.set(sessionAnswer);
      checkFailed.set(sessionAnswer === null);
      return of(sessionAnswer);
    }),
  };
  const orders = { templates: vi.fn(), get: vi.fn() };
  const posting = { post: vi.fn(), revise: vi.fn(), touchedElsewhere: of<string>() };
  const llm = { get: vi.fn() };
  const conversation = { clearedElsewhere: of<void>(), closedElsewhere: of<void>() };
  const shell = {
    close: vi.fn(),
    escape: vi.fn(),
    sent: vi.fn(),
    login: vi.fn(),
    toggleAnswer: vi.fn(),
    openSettings: vi.fn(),
    readyIfInShell: vi.fn(),
    dragIfInShell: vi.fn(),
    inShellWindow: vi.fn(() => true),
  };
  const speechSettings = { open: vi.fn() };
  let speechApi: FakeSpeechApi;

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const query = (selector: string): HTMLElement | null => element().querySelector(selector);

  const create = async (): Promise<void> => {
    fixture = TestBed.createComponent(BarComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  const settle = async (): Promise<void> => {
    await fixture.whenStable();
    fixture.detectChanges();
  };

  beforeEach(() => {
    vi.clearAllMocks();
    shell.inShellWindow.mockReturnValue(true);
    localStorage.clear();
    state.set(null);
    checkFailed.set(false);
    sessionAnswer = 'SignedIn';
    elsewhere = new Subject<string>();
    posting.touchedElsewhere = elsewhere.asObservable();
    cleared = new Subject<void>();
    panelClosed = new Subject<void>();
    conversation.clearedElsewhere = cleared.asObservable();
    conversation.closedElsewhere = panelClosed.asObservable();
    orders.templates.mockReturnValue(of([]));
    orders.get.mockReturnValue(of(orderOf()));
    llm.get.mockReturnValue(of({ configured: true, modelName: 'deepseek-chat', local: false }));
    speechApi = new FakeSpeechApi();
    TestBed.configureTestingModule({
      imports: [BarComponent],
      providers: [
        englishTranslation(),
        ...speechTesting(speechApi),
        { provide: AudioCaptureService, useValue: fakeAudioCapture() },
        { provide: SessionService, useValue: session },
        { provide: OrdersService, useValue: orders },
        { provide: OrderPostingService, useValue: posting },
        { provide: ConversationChannelService, useValue: conversation },
        { provide: WritingModelService, useValue: llm },
        { provide: ShellSignalService, useValue: shell },
        { provide: SpeechSettingsOpenerService, useValue: speechSettings },
      ],
    });
    useEnglish();
  });

  afterEach(() => TestBed.resetTestingModule());

  it('makes the page background transparent while it is open', async () => {
    await create();
    expect(document.documentElement.classList.contains('pennino-bar-page')).toBe(true);

    fixture.destroy();
    expect(document.documentElement.classList.contains('pennino-bar-page')).toBe(false);
  });

  it('takes a file dropped anywhere on the bar, also on the grip', async () => {
    await create();
    const event = new Event('drop', { bubbles: true, cancelable: true }) as DragEvent;
    Object.defineProperty(event, 'dataTransfer', { value: { types: ['Files'], files: [new File(['x'], 'alt.pdf')] } });

    query('#bar-grip')?.dispatchEvent(event);
    fixture.detectChanges();

    expect(event.defaultPrevented).toBe(true);
    expect(fixture.componentInstance.files().map((file) => file.name)).toEqual(['alt.pdf']);
  });

  it('posts the first text as a new order and tells the shell to show the chat panel', async () => {
    posting.post.mockReturnValue(of(questionTurn));
    await create();

    fixture.componentInstance.submit({ text: 'Mach mir eine Offerte', verbatim: false, templateKey: null, files: [] });
    await settle();

    expect(posting.post).toHaveBeenCalledWith({ text: 'Mach mir eine Offerte', verbatim: false, templateKey: null, files: [] });
    expect(shell.sent).toHaveBeenCalledWith('o1');
    expect(fixture.componentInstance.text()).toBe('');
    expect(fixture.componentInstance.revising()).toBe(true);
  });

  it('sends the next text as the next message of the same order', async () => {
    posting.post.mockReturnValue(of(questionTurn));
    posting.revise.mockReturnValue(of({ ...questionTurn, state: 'Open', round: 2 }));
    await create();
    fixture.componentInstance.submit({ text: 'Mach mir eine Offerte', verbatim: false, templateKey: null, files: [] });
    await settle();

    fixture.componentInstance.submit({ text: 'An die Muster AG', verbatim: false, templateKey: null, files: [] });
    await settle();

    expect(posting.revise).toHaveBeenCalledWith('o1', 'An die Muster AG', [], false);
    expect(posting.post).toHaveBeenCalledTimes(1);
    expect(shell.sent).toHaveBeenCalledTimes(2);
  });

  it('asks once in its row before a revision sends values typed in for placeholders to the model', async () => {
    posting.post.mockReturnValue(of(questionTurn));
    await create();
    fixture.componentInstance.submit({ text: 'Mach mir eine Offerte', verbatim: false, templateKey: null, files: [] });
    await settle();
    posting.revise.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'insertedValuesConfirm' } })));
    posting.revise.mockReturnValueOnce(of({ ...questionTurn, state: 'Open', round: 2 }));

    fixture.componentInstance.submit({ text: 'Kürzer bitte', verbatim: false, templateKey: null, files: [] });
    await settle();

    expect(query('#inserted-values-question')?.getAttribute('title')).toContain('go to the AI model');
    expect(query('#bar-error')).toBeNull();
    query('#inserted-values-confirm')?.click();
    await settle();

    expect(posting.revise).toHaveBeenNthCalledWith(2, 'o1', 'Kürzer bitte', [], true);
    expect(query('#inserted-values-question')).toBeNull();
    expect(shell.sent).toHaveBeenCalledTimes(2);
  });

  it('drops the pending question about inserted values when the bar follows another order', async () => {
    posting.post.mockReturnValue(of(questionTurn));
    await create();
    fixture.componentInstance.submit({ text: 'Mach mir eine Offerte', verbatim: false, templateKey: null, files: [] });
    await settle();
    posting.revise.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'insertedValuesConfirm' } })));
    fixture.componentInstance.submit({ text: 'Kürzer bitte', verbatim: false, templateKey: null, files: [] });
    await settle();
    orders.get.mockReturnValue(of(orderOf({ id: 'o2' })));

    elsewhere.next('o2');
    await settle();
    fixture.componentInstance.confirmInsertedValues();

    expect(query('#inserted-values-question')).toBeNull();
    expect(posting.revise).toHaveBeenCalledTimes(1);
  });

  it('starts a new order once the current one was released elsewhere (checked on focus)', async () => {
    posting.post.mockReturnValue(of(questionTurn));
    await create();
    fixture.componentInstance.submit({ text: 'Offerte', verbatim: false, templateKey: null, files: [] });
    await settle();

    orders.get.mockReturnValue(of(orderOf({ state: 'Released' })));
    window.dispatchEvent(new Event('focus'));
    await settle();

    expect(fixture.componentInstance.revising()).toBe(false);
  });

  it('follows an order that another window created or continued', async () => {
    await create();

    elsewhere.next('o1');
    await settle();

    expect(orders.get).toHaveBeenCalledWith('o1');
    expect(fixture.componentInstance.orderId()).toBe('o1');
  });

  it('shows the error and keeps the text when the API refuses', async () => {
    posting.post.mockReturnValue(throwError(() => new Error('refused')));
    await create();
    fixture.componentInstance.text.set('Offerte');

    fixture.componentInstance.submit({ text: 'Offerte', verbatim: false, templateKey: null, files: [] });
    await settle();

    expect(query('#bar-error')).not.toBeNull();
    expect(fixture.componentInstance.text()).toBe('Offerte');
    expect(shell.sent).not.toHaveBeenCalled();
  });

  it('reports ready to the shell when it starts', async () => {
    await create();

    expect(shell.readyIfInShell).toHaveBeenCalledTimes(1);
  });

  it('lays out grip, left chevron, input, settings gear and speech bubbles like Distill', async () => {
    await create();

    const ids = Array.from(element().querySelectorAll('#bar-row > button, #bar-row > app-order-input')).map((node) =>
      node.tagName === 'APP-ORDER-INPUT' ? 'input' : node.id,
    );
    expect(ids).toEqual(['bar-grip', 'bar-close', 'input', 'bar-settings', 'bar-answer']);
    expect(query('#bar-grip')?.getAttribute('title')).toBe('Move the bar');
    expect(query('#bar-close')?.getAttribute('title')).toBe('Close the bar');
  });

  it('asks the shell to drag on a primary press of the grip only', async () => {
    await create();

    query('#bar-grip')?.dispatchEvent(new MouseEvent('mousedown', { button: 2, bubbles: true }));
    query('#bar-grip')?.dispatchEvent(new MouseEvent('mousedown', { button: 0, bubbles: true }));

    expect(shell.dragIfInShell).toHaveBeenCalledTimes(1);
  });

  it('keeps grip and chevron without a session', async () => {
    sessionAnswer = 'SignedOut';
    await create();

    expect(query('#bar-grip')).not.toBeNull();
    expect(query('#bar-close')).not.toBeNull();
    expect(query('#bar-answer')).toBeNull();
    expect(query('#bar-settings')).toBeNull();
  });

  it('asks the shell to open the settings from the gear without touching the state of the chat panel', async () => {
    await create();

    expect(query('#bar-settings')?.getAttribute('title')).toBe('Settings');
    query('#bar-settings')?.click();
    fixture.detectChanges();

    expect(shell.openSettings).toHaveBeenCalledTimes(1);
    expect(query('#bar-answer')?.getAttribute('title')).toBe('Show conversation');
  });

  it('opens the settings like the gear from the hint that the local speech service does not answer, inside the shell', async () => {
    speechApi.statusValue = UNREADY_SPEECH;
    await create();

    query('#order-input-local-unreachable button')?.click();
    fixture.detectChanges();

    expect(shell.openSettings).toHaveBeenCalledTimes(1);
    expect(speechSettings.open).not.toHaveBeenCalled();
  });

  it('opens the speech section of the settings from that hint in a plain browser, where the gear signal would end on the start page', async () => {
    shell.inShellWindow.mockReturnValue(false);
    speechApi.statusValue = UNREADY_SPEECH;
    await create();

    query('#order-input-local-unreachable button')?.click();

    expect(speechSettings.open).toHaveBeenCalledTimes(1);
    expect(shell.openSettings).not.toHaveBeenCalled();
  });

  it('toggles the chat panel through the shell and flips its tooltip', async () => {
    await create();

    expect(query('#bar-answer')?.getAttribute('title')).toBe('Show conversation');
    query('#bar-answer')?.click();
    fixture.detectChanges();

    expect(shell.toggleAnswer).toHaveBeenCalledTimes(1);
    expect(query('#bar-answer')?.getAttribute('title')).toBe('Hide conversation');
    query('#bar-answer')?.click();
    fixture.detectChanges();
    expect(query('#bar-answer')?.getAttribute('title')).toBe('Show conversation');
  });

  it('folds back on the close command and leaves Escape to the shell, which hides a visible chat panel first', async () => {
    await create();
    query('#bar-answer')?.click();
    fixture.detectChanges();

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    fixture.detectChanges();
    expect(shell.escape).toHaveBeenCalledTimes(1);
    expect(shell.close).not.toHaveBeenCalled();
    expect(query('#bar-answer')?.getAttribute('title')).toBe('Show conversation');

    query('#bar-close')?.click();
    expect(shell.close).toHaveBeenCalledTimes(1);
  });

  it('shows its speech-bubbles command as show again when the chat panel reports that it was closed', async () => {
    await create();
    query('#bar-answer')?.click();
    fixture.detectChanges();
    expect(query('#bar-answer')?.getAttribute('title')).toBe('Hide conversation');

    panelClosed.next();
    fixture.detectChanges();

    expect(query('#bar-answer')?.getAttribute('title')).toBe('Show conversation');
  });

  it('starts a new order after the owner started a new conversation in the chat panel', async () => {
    posting.post.mockReturnValue(of(questionTurn));
    await create();
    fixture.componentInstance.submit({ text: 'Mach mir eine Offerte', verbatim: false, templateKey: null, files: [] });
    await settle();
    expect(fixture.componentInstance.revising()).toBe(true);

    cleared.next();
    await settle();
    fixture.componentInstance.submit({ text: 'Ein Brief an Frau Muster', verbatim: false, templateKey: null, files: [] });
    await settle();

    expect(fixture.componentInstance.orderId()).toBe('o1');
    expect(posting.post).toHaveBeenCalledTimes(2);
    expect(posting.revise).not.toHaveBeenCalled();
  });

  it('drops a recording on Escape and hands only the next Escape to the shell', async () => {
    localStorage.setItem('pennino.talk-mode', 'on');
    await create();
    query('#order-input-line')?.dispatchEvent(new KeyboardEvent('keydown', { key: ' ', bubbles: true, cancelable: true }));
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();
    expect(query('#order-input-meter')).not.toBeNull();

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    expect(shell.escape).not.toHaveBeenCalled();
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    expect(shell.escape).toHaveBeenCalledTimes(1);
  });

  it('asks to sign in without a session and opens the sign-in page through the shell', async () => {
    sessionAnswer = 'SignedOut';
    await create();

    expect(query('#bar-sign-in-hint')?.textContent).toContain('Please sign in');
    expect(query('app-order-input')).toBeNull();
    expect(orders.templates).not.toHaveBeenCalled();
    query('#bar-sign-in')?.click();
    expect(shell.login).toHaveBeenCalled();
  });

  it('checks the session again when the bar gets the focus back', async () => {
    sessionAnswer = 'SignedOut';
    await create();

    sessionAnswer = 'SignedIn';
    window.dispatchEvent(new Event('focus'));
    await settle();

    expect(query('app-order-input')).not.toBeNull();
    expect(orders.templates).toHaveBeenCalled();
  });

  it('says when Pennino cannot be reached', async () => {
    sessionAnswer = null;
    await create();

    expect(query('#bar-unreachable')).not.toBeNull();
  });
});
