// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { HttpErrorResponse } from '@angular/common/http';
import { DOCUMENT } from '@angular/common';
import { Injector, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, Subject, throwError } from 'rxjs';
import { OrderPostingService } from '../../application/orders/order-posting.service';
import { OrdersService } from '../../application/orders/orders.service';
import { ConversationChannelService } from '../../application/panel/conversation-channel.service';
import { SessionService } from '../../application/session/session.service';
import { WritingModelService } from '../../application/settings/writing-model.service';
import { ShellFoldService } from '../../application/shell/shell-fold.service';
import { ShellSignalService } from '../../application/shell/shell-signal.service';
import * as barSignals from '../../domain/constants/bar-signal.constants';
import { SpeechSettingsOpenerService } from '../../application/speech/speech-settings-opener.service';
import { OrderDetail } from '../../domain/models/orders/order-detail.interface';
import { OrderTurn } from '../../domain/models/orders/order-turn.interface';
import { SessionState } from '../../domain/models/session/session-state.type';
import { By } from '@angular/platform-browser';
import { KcBarFieldDirective, KcBarOrigin } from '@cogiart/common/bar';
import { KcLinkedSignInService, KcShellSignOutService, KcSignInPhase, KcSignInPhaseName } from '@cogiart/common/auth';
import { KcKeepPageService, KcUnsavedInputService } from '@cogiart/common/core';
import { beforeInput, inputEvent, pasteEvent } from '@cogiart/common/bar/testing/input-events.testing';
import { AudioCaptureService } from '@cogiart/common/speech/media/audio-capture.service';
import { MicrophoneAccessService } from '@cogiart/common/speech/media/microphone-access.service';
import { MicrophoneProbe } from '@cogiart/common/speech/shared/microphone-probe.type';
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

const HELD_LONG_ENOUGH_MS = 350;
const TALK_MODE_STORAGE_KEY = 'dictor.talk-mode';

describe('BarComponent', () => {
  let fixture: ComponentFixture<BarComponent>;
  let elsewhere: Subject<string>;
  let cleared: Subject<void>;
  let panelClosed: Subject<void>;
  let folded: Subject<void>;
  let sessionAnswer: SessionState | null;
  const state = signal<SessionState | null>(null);
  const checkFailed = signal(false);
  const signInAtHouse = signal(false);
  const session = {
    state,
    checkFailed,
    signInAtHouse,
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
  let takesPart = false;
  const phase = signal<KcSignInPhaseName>(KcSignInPhase.IDLE);
  const holding = signal(false);
  let connection: string | null = 'My Source';
  const linked = {
    takesPart: () => takesPart,
    sourceName: () => 'My Source',
    connection: () => connection,
    loadSource: vi.fn(),
    phase,
    open: vi.fn(() => Promise.resolve(false)),
    signIn: vi.fn(() => Promise.resolve(false)),
    retryQuietly: vi.fn(() => Promise.resolve(false)),
  };
  const keptSignedOut = signal(false);
  const commonSignOut = { holding, keptSignedOut, release: vi.fn() };
  let speechApi: FakeSpeechApi;

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const query = <T extends HTMLElement = HTMLElement>(selector: string): T | null => element().querySelector<T>(selector);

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

  const field = (): HTMLInputElement => query('#bar-field') as HTMLInputElement;
  const runs = (): readonly { origin: string; text: string }[] =>
    fixture.debugElement.query(By.directive(KcBarFieldDirective)).injector.get(KcBarFieldDirective).runs();

  const typeInField = (text: string): void => {
    field().dispatchEvent(beforeInput('insertText', text));
    field().value += text;
    field().dispatchEvent(inputEvent('insertText', text));
    fixture.detectChanges();
  };

  const pressEnter = (init: KeyboardEventInit = {}): KeyboardEvent => {
    const event = new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true, ...init });
    field().dispatchEvent(event);
    return event;
  };

  const talkInField = async (text: string, correction: 'corrected' | 'uncorrected-timeout'): Promise<void> => {
    field().dispatchEvent(new KeyboardEvent('keydown', { key: ' ', bubbles: true, cancelable: true }));
    await new Promise((resolve) => setTimeout(resolve));
    await new Promise((resolve) => setTimeout(resolve, HELD_LONG_ENOUGH_MS));
    await new Promise((resolve) => setTimeout(resolve, HELD_LONG_ENOUGH_MS));
    document.dispatchEvent(new KeyboardEvent('keyup', { key: ' ' }));
    await new Promise((resolve) => setTimeout(resolve));
    const request = speechApi.transcriptions.at(-1);
    request?.answer.next({ text, correction });
    request?.answer.complete();
    await settle();
  };

  beforeEach(() => {
    vi.clearAllMocks();
    shell.inShellWindow.mockReturnValue(true);
    localStorage.clear();
    state.set(null);
    checkFailed.set(false);
    signInAtHouse.set(false);
    sessionAnswer = 'SignedIn';
    takesPart = false;
    phase.set(KcSignInPhase.IDLE);
    holding.set(false);
    keptSignedOut.set(false);
    elsewhere = new Subject<string>();
    posting.touchedElsewhere = elsewhere.asObservable();
    cleared = new Subject<void>();
    panelClosed = new Subject<void>();
    folded = new Subject<void>();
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
        {
          provide: MicrophoneAccessService,
          useValue: { probe: vi.fn(async (): Promise<MicrophoneProbe> => 'ok'), microphoneGranted: vi.fn(async () => false) },
        },
        { provide: SessionService, useValue: session },
        { provide: KcLinkedSignInService, useValue: linked },

        { provide: KcShellSignOutService, useValue: commonSignOut },
        { provide: OrdersService, useValue: orders },
        { provide: OrderPostingService, useValue: posting },
        { provide: ConversationChannelService, useValue: conversation },
        { provide: WritingModelService, useValue: llm },
        { provide: ShellSignalService, useValue: shell },
        { provide: SpeechSettingsOpenerService, useValue: speechSettings },
        { provide: ShellFoldService, useValue: { folded$: folded } },
      ],
    });
    useEnglish();
  });

  afterEach(() => TestBed.resetTestingModule());

  it('does nothing for a command of the bar it does not know', async () => {
    await create();
    const signIn = vi.spyOn(fixture.componentInstance, 'signIn');

    fixture.componentInstance.run({ kind: 'button', key: 'nothing-known' });

    expect(signIn).not.toHaveBeenCalled();
    fixture.componentInstance.run({ kind: 'button', key: 'sign-in' });
    expect(signIn).toHaveBeenCalledOnce();
  });

  it('makes the page background transparent while it is open', async () => {
    await create();
    expect(document.documentElement.classList.contains('dictor-bar-page')).toBe(true);

    fixture.destroy();
    expect(document.documentElement.classList.contains('dictor-bar-page')).toBe(false);
  });

  it('takes a file dropped anywhere on the bar, also on the grip', async () => {
    await create();
    const event = new Event('drop', { bubbles: true, cancelable: true }) as DragEvent;
    Object.defineProperty(event, 'dataTransfer', { value: { types: ['Files'], files: [new File(['x'], 'alt.pdf')] } });

    query('.kc-bar-grip')?.dispatchEvent(event);
    fixture.detectChanges();

    expect(event.defaultPrevented).toBe(true);
    expect(fixture.componentInstance.files().map((file) => file.name)).toEqual(['alt.pdf']);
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

  it('lays out role icon, grip, fold, field, paperclip, microphone, send and speech bubbles on the library frame, and no gear', async () => {
    await create();

    const labelOf = (node: Element): string | null => {
      if (node.id === 'bar-field') return 'field';
      if (node.tagName === 'APP-BAR-ATTACHMENTS') return 'attachments';
      const known = ['kc-bar-role-icon', 'kc-bar-grip', 'kc-bar-fold', 'kc-bar-microphone-wrap', 'kc-bar-send', 'kc-bar-conversation'];
      const name = known.find((cls) => node.classList.contains(cls));
      return name === undefined ? null : name.replace('kc-bar-', '').replace('-wrap', '');
    };
    const order = Array.from(element().querySelectorAll('.kc-bar-row > *'))
      .map(labelOf)
      .filter((label) => label !== null);
    expect(order).toEqual(['role-icon', 'grip', 'fold', 'field', 'attachments', 'microphone', 'send', 'conversation']);
    expect(query('#bar-settings')).toBeNull();
  });

  it('shows the write role: the violet stripe class, the mouth icon and the role name "Dictor"', async () => {
    await create();

    expect(query('.kc-bar-row')?.classList.contains('kc-bar-role-write')).toBe(true);
    expect(query('.kc-bar-role-icon kc-icon-mouth')).not.toBeNull();
    expect(query('.kc-bar-role-icon')?.getAttribute('title')).toBe('Dictor');
    expect(query('.kc-bar-row')?.getAttribute('aria-label')).toContain('Dictor');
  });

  it('sends the typed text on Enter, with its origin Typed, and on the send command', async () => {
    posting.post.mockReturnValue(of(questionTurn));
    await create();

    typeInField('Mach mir eine Offerte');
    expect(runs()).toEqual([{ origin: KcBarOrigin.TYPED, text: 'Mach mir eine Offerte' }]);
    const event = pressEnter();
    await settle();

    expect(event.defaultPrevented).toBe(true);
    expect(posting.post).toHaveBeenCalledWith({ text: 'Mach mir eine Offerte', verbatim: false, templateKey: null, files: [] });
    expect(shell.sent).toHaveBeenCalledWith('o1');
    expect(field().value).toBe('');

    posting.revise.mockReturnValue(of({ ...questionTurn, state: 'Open', round: 2 }));
    typeInField('An die Muster AG');
    (query('.kc-bar-send') as HTMLButtonElement).click();
    await settle();
    expect(posting.revise).toHaveBeenCalledWith('o1', 'An die Muster AG', [], false);
  });

  it('keeps Shift+Enter and an empty field from sending', async () => {
    await create();

    expect(query<HTMLButtonElement>('.kc-bar-send')?.disabled).toBe(true);
    pressEnter();
    typeInField('Hallo');
    expect(query<HTMLButtonElement>('.kc-bar-send')?.disabled).toBe(false);
    const shifted = pressEnter({ shiftKey: true });

    expect(shifted.defaultPrevented).toBe(false);
    expect(posting.post).not.toHaveBeenCalled();
  });

  it('takes a pasted text as foreign, keeps it in the field and sends it on Enter', async () => {
    posting.post.mockReturnValue(of(questionTurn));
    await create();

    field().dispatchEvent(pasteEvent('Brief an Frau Muster'));
    field().value = 'Brief an Frau Muster';
    field().dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();

    expect(runs()).toEqual([{ origin: KcBarOrigin.FOREIGN, text: 'Brief an Frau Muster' }]);
    expect(fixture.componentInstance.text()).toBe('Brief an Frau Muster');
    pressEnter();
    await settle();
    expect(posting.post).toHaveBeenCalledWith({ text: 'Brief an Frau Muster', verbatim: false, templateKey: null, files: [] });
  });

  it('takes a dictated text into the field announced with its origin, appended to the typed text, and never sends it', async () => {
    localStorage.setItem(TALK_MODE_STORAGE_KEY, 'on');
    await create();
    typeInField('Offerte an');

    await talkInField('Muster AG', 'corrected');

    expect(fixture.componentInstance.text()).toBe('Offerte an Muster AG');
    expect(field().value).toBe('Offerte an Muster AG');
    expect(runs().map((run) => run.origin)).toEqual([KcBarOrigin.TYPED, KcBarOrigin.DICTATED]);
    expect(posting.post).not.toHaveBeenCalled();
  });

  it('marks a text that came back without its correction until it is sent or the field is emptied', async () => {
    localStorage.setItem(TALK_MODE_STORAGE_KEY, 'on');
    posting.post.mockReturnValue(of(questionTurn));
    await create();

    await talkInField('offerte an muster ag', 'uncorrected-timeout');

    expect(field().classList).toContain('bar-field-uncorrected');
    expect(query('.kc-bar-uncorrected')).not.toBeNull();
    pressEnter();
    await settle();
    expect(query('.kc-bar-uncorrected')).toBeNull();
  });

  it('switches the talk mode on a click on the microphone and puts the focus into the field', async () => {
    await create();
    const mic = (): HTMLButtonElement | null => query<HTMLButtonElement>('.kc-bar-microphone');
    expect(mic()?.getAttribute('aria-pressed')).toBe('false');
    expect(field().placeholder).toBe('What do you need?');

    mic()?.click();
    await new Promise((resolve) => setTimeout(resolve));
    await settle();

    expect(mic()?.getAttribute('aria-pressed')).toBe('true');
    expect(field().placeholder).toBe('Hold the space bar and speak, or type');
    expect(document.activeElement).toBe(field());
  });

  it('draws the microphone locked while the recognition is not ready', async () => {
    speechApi.statusValue = UNREADY_SPEECH;
    await create();

    expect(query('.kc-bar-microphone')?.getAttribute('aria-disabled')).toBe('true');
  });

  it('asks the shell to drag on a primary press of the grip only', async () => {
    await create();

    query('.kc-bar-grip')?.dispatchEvent(new MouseEvent('mousedown', { button: 2, bubbles: true }));
    query('.kc-bar-grip')?.dispatchEvent(new MouseEvent('mousedown', { button: 0, bubbles: true }));

    expect(shell.dragIfInShell).toHaveBeenCalledTimes(1);
  });

  it('keeps grip and chevron without a session', async () => {
    sessionAnswer = 'SignedOut';
    await create();

    expect(query('.kc-bar-grip')).not.toBeNull();
    expect(query('.kc-bar-fold')).not.toBeNull();
    expect(query('.kc-bar-conversation')).toBeNull();
    expect(query('.kc-bar-microphone')).toBeNull();
    expect(query('#bar-field')).toBeNull();
    expect(query('#bar-settings')).toBeNull();
  });

  it('opens the settings from the hint that the local speech service does not answer, inside the shell', async () => {
    speechApi.statusValue = UNREADY_SPEECH;
    await create();

    query('kc-speech-local-unreachable-hint button')?.click();
    fixture.detectChanges();

    expect(shell.openSettings).toHaveBeenCalledTimes(1);
    expect(speechSettings.open).not.toHaveBeenCalled();
  });

  it('opens the speech section of the settings from that hint in a plain browser, where the settings signal would end on the start page', async () => {
    shell.inShellWindow.mockReturnValue(false);
    speechApi.statusValue = UNREADY_SPEECH;
    await create();

    query('kc-speech-local-unreachable-hint button')?.click();

    expect(speechSettings.open).toHaveBeenCalledTimes(1);
    expect(shell.openSettings).not.toHaveBeenCalled();
  });

  it('toggles the chat panel through the shell and marks the conversation button as expanded or collapsed', async () => {
    await create();

    expect(query('.kc-bar-conversation')?.getAttribute('aria-expanded')).toBe('false');
    query('.kc-bar-conversation')?.click();
    fixture.detectChanges();

    expect(shell.toggleAnswer).toHaveBeenCalledTimes(1);
    expect(query('.kc-bar-conversation')?.getAttribute('aria-expanded')).toBe('true');
    expect(query('.kc-bar-conversation')?.hasAttribute('aria-pressed')).toBe(false);
    expect(query('.kc-bar-conversation')?.hasAttribute('aria-controls')).toBe(false);
    query('.kc-bar-conversation')?.click();
    fixture.detectChanges();
    expect(query('.kc-bar-conversation')?.getAttribute('aria-expanded')).toBe('false');
  });

  it('folds back on the close command and leaves Escape to the shell, which hides a visible chat panel first', async () => {
    await create();
    query('.kc-bar-conversation')?.click();
    fixture.detectChanges();

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    fixture.detectChanges();
    expect(shell.escape).toHaveBeenCalledTimes(1);
    expect(shell.close).not.toHaveBeenCalled();
    expect(query('.kc-bar-conversation')?.getAttribute('aria-expanded')).toBe('false');

    (query('.kc-bar-fold') as HTMLButtonElement).click();
    expect(shell.close).toHaveBeenCalledTimes(1);
  });

  it('marks the conversation button as collapsed again when the chat panel reports that it was closed', async () => {
    await create();
    query('.kc-bar-conversation')?.click();
    fixture.detectChanges();
    expect(query('.kc-bar-conversation')?.getAttribute('aria-expanded')).toBe('true');

    panelClosed.next();
    fixture.detectChanges();

    expect(query('.kc-bar-conversation')?.getAttribute('aria-expanded')).toBe('false');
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
    localStorage.setItem(TALK_MODE_STORAGE_KEY, 'on');
    await create();
    field().dispatchEvent(new KeyboardEvent('keydown', { key: ' ', bubbles: true, cancelable: true }));
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();
    expect(query('.kc-bar-level')).not.toBeNull();

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    expect(shell.escape).not.toHaveBeenCalled();
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    expect(shell.escape).toHaveBeenCalledTimes(1);
  });

  it('asks to sign in without a session and opens the sign-in page through the shell', async () => {
    sessionAnswer = 'SignedOut';
    await create();

    expect(query('#bar-sign-in-hint')?.textContent).toContain('Please sign in');
    expect(query('#bar-field')).toBeNull();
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

    expect(query('#bar-field')).not.toBeNull();
    expect(orders.templates).toHaveBeenCalled();
  });

  it('says when Dictor cannot be reached', async () => {
    sessionAnswer = null;
    await create();

    expect(query('#bar-unreachable')).not.toBeNull();
  });

  it('drops a dictated text that arrives while an order is being sent', async () => {
    posting.post.mockReturnValue(new Subject<OrderTurn>());
    await create();
    typeInField('Offerte an');
    pressEnter();
    fixture.detectChanges();
    expect(fixture.componentInstance.busy()).toBe(true);

    fixture.componentInstance.onDictated({ text: 'Muster AG', origin: KcBarOrigin.DICTATED, beforeCleanup: null });
    fixture.detectChanges();

    expect(fixture.componentInstance.text()).toBe('Offerte an');
    expect(runs().map((run) => run.text).join('')).toBe('Offerte an');
  });

  describe('the shared sign-in', () => {
    const hint = (): string => query('#bar-sign-in-hint')?.textContent?.trim() ?? '';
    const signedOut = async (now: KcSignInPhaseName): Promise<void> => {
      takesPart = true;
      sessionAnswer = 'SignedOut';
      phase.set(now);
      await create();
    };

    it('asks the source silently as soon as there is no session, and again on focus', async () => {
      await signedOut(KcSignInPhase.OPENING);

      expect(linked.open).toHaveBeenCalled();
      expect(hint()).toBe('auth.linked.opening');
      expect(query('#bar-sign-in')).toBeNull();

      window.dispatchEvent(new Event('focus'));
      expect(linked.retryQuietly).toHaveBeenCalled();
    });

    it('offers "Sign in", which leads to the source', async () => {
      await signedOut(KcSignInPhase.NEEDS_PERSON);

      query('#bar-sign-in')?.click();

      expect(linked.signIn).toHaveBeenCalled();
      expect(shell.login).not.toHaveBeenCalled();
    });

    it('names the unreachable source and leads to the own password', async () => {
      await signedOut(KcSignInPhase.SOURCE_UNREACHABLE);

      expect(hint()).toBe('My Source cannot be reached. Use your own password.');
      query('#bar-sign-in')?.click();
      await settle();
      expect(linked.signIn).toHaveBeenCalled();
      expect(shell.login).toHaveBeenCalled();
    });

    it('checks the session again once the source signed it in', async () => {
      await signedOut(KcSignInPhase.OPENING);
      sessionAnswer = 'SignedIn';

      phase.set(KcSignInPhase.SIGNED_IN);
      await settle();

      expect(field()).not.toBeNull();
    });

    it('says that the source can not be used and leads to the own password', async () => {
      await signedOut(KcSignInPhase.OWN_SIGN_IN);

      expect(hint()).toBe('No sign-in through My Source. Use your own password.');
      query('#bar-sign-in')?.click();
      await settle();
      expect(shell.login).toHaveBeenCalled();
    });

    it('asks no questions about a source after the own password was chosen', async () => {
      await signedOut(KcSignInPhase.OWN_CHOSEN);

      expect(hint()).toBe('Please sign in');
      query('#bar-sign-in')?.click();
      expect(linked.signIn).toHaveBeenCalled();
    });

    it('opens no window after a visible sign-in that worked', async () => {
      linked.signIn.mockResolvedValueOnce(true);
      await signedOut(KcSignInPhase.OWN_SIGN_IN);

      query('#bar-sign-in')?.click();
      await settle();

      expect(shell.login).not.toHaveBeenCalled();
    });

    it('asks again when the bar becomes visible, not while it has a session', async () => {
      await signedOut(KcSignInPhase.NEEDS_PERSON);
      linked.retryQuietly.mockClear();

      document.dispatchEvent(new Event('visibilitychange'));
      expect(linked.retryQuietly).toHaveBeenCalledTimes(1);

      sessionAnswer = 'SignedIn';
      window.dispatchEvent(new Event('focus'));
      await settle();
      linked.retryQuietly.mockClear();
      window.dispatchEvent(new Event('focus'));
      document.dispatchEvent(new Event('visibilitychange'));
      expect(linked.retryQuietly).not.toHaveBeenCalled();
    });

    it.each<[KcSignInPhaseName, string]>([
      [KcSignInPhase.SOURCE_UNREACHABLE, 'My Source cannot be reached. Try again later.'],
      [KcSignInPhase.OWN_SIGN_IN, 'No sign-in through My Source. Try again in the window.'],
    ])('speaks of no own password where the app signs in at the house: %s', async (now, words) => {
      signInAtHouse.set(true);

      await signedOut(now);

      expect(hint()).toBe(words);
    });

    it('names no source while there is no link', async () => {
      connection = null;

      await signedOut(KcSignInPhase.OWN_SIGN_IN);

      expect(hint()).toBe('Please sign in');
      expect(linked.loadSource).toHaveBeenCalled();
      connection = 'My Source';
    });

    it('leads to the setup when there is no owner yet', async () => {
      takesPart = true;
      sessionAnswer = 'SetupRequired';

      await create();

      expect(linked.open).not.toHaveBeenCalled();
      expect(hint()).toBe('Please sign in');
      query('#bar-sign-in')?.click();
      expect(shell.login).toHaveBeenCalled();
    });

    it('asks nothing in a plain browser', async () => {
      sessionAnswer = 'SignedOut';
      await create();

      expect(linked.open).not.toHaveBeenCalled();
      expect(hint()).toBe('Please sign in');
    });

    it('reports a typed text, so a sign-out does not take it away', async () => {
      await create();
      const unsaved = TestBed.inject(KcUnsavedInputService);
      expect(unsaved.state()).toBeNull();

      typeInField('Am Freitag');

      expect(unsaved.state()).toBe('input');
    });

    it('keeps half a letter while signing out, and says signed out only once the session has ended', async () => {
      await create();
      typeInField('Am Freitag');

      holding.set(true);
      await settle();

      expect(field().value).toBe('Am Freitag');
      expect(fixture.componentInstance.canSend()).toBe(false);
      expect(query('#bar-signed-out')).toBeNull();
      expect(query('#bar-signed-out-continue')).toBeNull();

      keptSignedOut.set(true);
      await settle();

      expect(field().value).toBe('Am Freitag');
      expect(query('#bar-signed-out')).not.toBeNull();
      expect(query('#bar-signed-out-continue')).not.toBeNull();
    });

    it('keeps the text after a sign-out elsewhere and goes on only when the owner says so', async () => {
      await create();
      typeInField('Am Freitag');

      holding.set(true);
      keptSignedOut.set(true);
      await settle();

      expect(field().value).toBe('Am Freitag');
      expect(query('#bar-signed-out')).not.toBeNull();
      expect(fixture.componentInstance.canSend()).toBe(false);
      expect(query('.kc-bar-send')).toBeNull();
      query('#bar-signed-out-continue')?.click();
      expect(commonSignOut.release).toHaveBeenCalled();
    });
  });

  describe('unbinding from the order', () => {
    const revise = async (): Promise<void> => {
      posting.post.mockReturnValue(of(questionTurn));
      await create();
      typeInField('Mach mir eine Offerte');
      pressEnter();
      await settle();
    };
    const newLetter = (): HTMLButtonElement | null => query<HTMLButtonElement>('#bar-unbind');

    it('offers no new letter and no revising status without an open draft', async () => {
      await create();

      expect(newLetter()).toBeNull();
      expect(query('#bar-revising')).toBeNull();
    });

    const status = (): HTMLElement | null => query('#bar-revising');

    it('names the order in the empty field, without a line beside it, and offers to let it go', async () => {
      await revise();

      expect(field().placeholder).toBe('Answer to: Offerte');
      expect(status()?.querySelector('.bar-target-text')).toBeNull();
      expect(status()?.querySelector('[role="status"].sr-only')?.textContent?.trim()).toBe('Answer to: Offerte');
      expect(newLetter()?.getAttribute('aria-label')).toBe('New order instead of “Offerte” (Alt+N)');
      expect(newLetter()?.getAttribute('aria-keyshortcuts')).toBe('Alt+N');
      const order = [...element().querySelectorAll('#bar-field, #bar-unbind, app-bar-attachments')].map((node) => node.id || 'attachments');
      expect(order).toEqual(['bar-field', 'bar-unbind', 'attachments']);
      expect(field().classList).toContain('bar-field-unbindable');
    });

    it('takes the subject again after every turn, since a draft renames the order', async () => {
      await revise();
      orders.get.mockReturnValue(of(orderOf({ subject: 'Zusage an den Maler' })));
      posting.revise.mockReturnValue(of(questionTurn));

      typeInField('An den Maler');
      pressEnter();
      await settle();

      expect(field().placeholder).toBe('Answer to: Zusage an den Maler');
    });

    it('shows the target briefly beside a typed text, with the full subject as title and for screen readers', async () => {
      await revise();
      typeInField('Am Freitag');

      const shown = status()?.querySelector('.bar-target-text');
      expect(shown?.querySelector('[aria-hidden="true"]')?.textContent?.trim()).toBe('To: Offerte');
      expect(shown?.querySelector('.sr-only')?.textContent?.trim()).toBe('Answer to: Offerte');
      expect(shown?.getAttribute('title')).toBe('Answer to: Offerte');
      expect(status()?.querySelector('button')).toBeNull();
      expect(newLetter()).not.toBeNull();
    });

    it.each([
      ['the command', (): void => newLetter()!.click()],
      [
        'Alt+N',
        (): void => {
          field().dispatchEvent(new KeyboardEvent('keydown', { key: 'n', altKey: true, bubbles: true, cancelable: true }));
        },
      ],
    ])('starts a new letter with %s, keeps the unsent text and leaves the old draft alone', async (_way, start) => {
      await revise();
      typeInField('Lieber Herr Muster');

      start();
      await settle();

      expect(newLetter()).toBeNull();
      expect(query('#bar-revising')).toBeNull();
      expect(query('#bar-new-target')?.textContent).toContain('→ New order');
      expect(field().value).toBe('Lieber Herr Muster');
      expect(posting.revise).not.toHaveBeenCalled();
      pressEnter();
      await settle();
      expect(posting.post).toHaveBeenCalledTimes(2);
      expect(posting.revise).not.toHaveBeenCalled();
    });

    it('leaves the row to the question about inserted values while it is asked', async () => {
      await revise();

      fixture.componentInstance.awaitingConsent.set({ text: 'x', verbatim: false, templateKey: null, files: [] });
      await settle();

      expect(newLetter()).toBeNull();
    });

    it('leaves the row to the level meter while a recording runs', async () => {
      localStorage.setItem(TALK_MODE_STORAGE_KEY, 'on');
      await revise();

      field().dispatchEvent(new KeyboardEvent('keydown', { key: ' ', bubbles: true, cancelable: true }));
      await new Promise((resolve) => setTimeout(resolve));
      fixture.detectChanges();

      expect(query('.kc-bar-level')).not.toBeNull();
      expect(newLetter()).toBeNull();
      document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    });

    it('does not take the old letter up again when a check that was still running answers', async () => {
      await revise();
      const late = new Subject<OrderDetail>();
      orders.get.mockReturnValue(late);
      fixture.componentInstance.onFocus();

      newLetter()!.click();
      late.next(orderOf());
      await settle();

      expect(newLetter()).toBeNull();
    });

    it('asks again for the writing model when it gets the focus, since the bar is no longer loaded anew', async () => {
      llm.get.mockReturnValue(of({ configured: false, modelName: null, local: false }));
      await create();
      llm.get.mockReturnValue(of({ configured: true, modelName: 'deepseek-chat', local: false }));

      fixture.componentInstance.onFocus();
      await settle();

      expect(fixture.componentInstance.modelConfigured()).toBe(true);
    });

    it('ends a recording when the shell folds and keeps text and draft', async () => {
      await revise();
      typeInField('Ungesendet');
      const toggle = vi.spyOn(fixture.componentInstance.speech, 'toggle');
      vi.spyOn(fixture.componentInstance.speech, 'phase').mockReturnValue('recording');

      folded.next();
      await settle();

      expect(toggle).toHaveBeenCalledOnce();
      expect(field().value).toBe('Ungesendet');
      expect(fixture.componentInstance.revising()).toBe(true);
    });
  });

  describe('signals to the shell', () => {
    const SHELL_SEARCH = '?shell=1';
    const SIGNAL_URL_SUFFIX = '_URL';
    const ORDER_ID = 'o1';
    const FORWARDED_SIGNALS = ['close', 'escape', 'sent', 'login', 'toggleAnswer', 'openSettings', 'readyIfInShell', 'dragIfInShell'] as const;
    const SIGNAL_NAMES = Object.keys(barSignals).filter((name) => name.endsWith(SIGNAL_URL_SUFFIX));

    const useRealShell = (): ReturnType<typeof vi.fn> => {
      const assign = vi.fn();
      const view = { location: { assign, search: SHELL_SEARCH } };
      const injector = Injector.create({
        providers: [{ provide: DOCUMENT, useValue: { defaultView: view } }, KcKeepPageService, ShellSignalService],
      });
      const real = injector.get(ShellSignalService);
      for (const name of FORWARDED_SIGNALS) shell[name].mockImplementation((...args: string[]) => real[name](...(args as [string])));
      return assign;
    };

    afterEach(() => {
      for (const name of FORWARDED_SIGNALS) shell[name].mockReset();
    });

    const sentUrl = `${barSignals.BAR_SENT_URL}?${barSignals.BAR_ORDER_PARAMETER}=${ORDER_ID}`;

    const triggers: Record<string, { expected: string; act: () => Promise<void>; signedOut?: boolean }> = {
      BAR_READY_URL: { expected: `${barSignals.BAR_READY_URL}?contract=1`, act: async () => undefined },
      BAR_DRAG_URL: {
        expected: barSignals.BAR_DRAG_URL,
        act: async () => {
          query('.kc-bar-grip')?.dispatchEvent(new MouseEvent('mousedown', { button: 0, bubbles: true }));
        },
      },
      BAR_CLOSE_URL: {
        expected: barSignals.BAR_CLOSE_URL,
        act: async () => {
          (query('.kc-bar-fold') as HTMLButtonElement).click();
        },
      },
      BAR_SENT_URL: {
        expected: sentUrl,
        act: async () => {
          posting.post.mockReturnValue(of(questionTurn));
          typeInField('Offerte');
          (query('.kc-bar-send') as HTMLButtonElement).click();
          await settle();
        },
      },
      BAR_ESCAPE_URL: {
        expected: barSignals.BAR_ESCAPE_URL,
        act: async () => {
          document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
        },
      },
      BAR_TOGGLE_ANSWER_URL: {
        expected: barSignals.BAR_TOGGLE_ANSWER_URL,
        act: async () => {
          (query('.kc-bar-conversation') as HTMLButtonElement).click();
        },
      },
      BAR_SETTINGS_URL: {
        expected: barSignals.BAR_SETTINGS_URL,
        act: async () => {
          fixture.componentInstance.openSettings();
        },
      },
      BAR_LOGIN_URL: {
        expected: barSignals.BAR_LOGIN_URL,
        signedOut: true,
        act: async () => {
          (query('#bar-sign-in') as HTMLButtonElement).click();
        },
      },
    };

    it('has an action for every signal constant, so a new signal cannot slip in untested', () => {
      expect(Object.keys(triggers).sort()).toEqual([...SIGNAL_NAMES].sort());
    });

    for (const [name, trigger] of Object.entries(triggers)) {
      it(`${name}: the same action still sends ${trigger.expected}`, async () => {
        const assign = useRealShell();
        if (trigger.signedOut) sessionAnswer = 'SignedOut';
        await create();

        await trigger.act();
        fixture.detectChanges();

        expect(assign.mock.calls.map((call) => call[0])).toContain(trigger.expected);
      });
    }
  });
});
