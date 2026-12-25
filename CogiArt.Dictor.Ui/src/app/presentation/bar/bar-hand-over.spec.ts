// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { KC_HANDOVER_ID, KcBarFieldDirective, KcBarOrigin } from '@cogiart/common/bar';
import { beforeInput, inputEvent, pasteEvent } from '@cogiart/common/bar/testing/input-events.testing';
import { LanguageService } from '@cogiart/common/language';
import { AudioCaptureService } from '@cogiart/common/speech/media/audio-capture.service';
import { MicrophoneAccessService } from '@cogiart/common/speech/media/microphone-access.service';
import { MicrophoneProbe } from '@cogiart/common/speech/shared/microphone-probe.type';
import { FakeShell, fakeShell } from '@cogiart/common/testing/fake-shell.testing';
import { ThemeService } from '@cogiart/common/theme';
import { of, Subject } from 'rxjs';
import { OrderPostingService } from '../../application/orders/order-posting.service';
import { OrdersService } from '../../application/orders/orders.service';
import { ConversationChannelService } from '../../application/panel/conversation-channel.service';
import { SessionService } from '../../application/session/session.service';
import { WritingModelService } from '../../application/settings/writing-model.service';
import { ShellFoldService } from '../../application/shell/shell-fold.service';
import { ShellSignalService } from '../../application/shell/shell-signal.service';
import { SpeechSettingsOpenerService } from '../../application/speech/speech-settings-opener.service';
import { OrderTurn } from '../../domain/models/orders/order-turn.interface';
import { SessionState } from '../../domain/models/session/session-state.type';
import { fakeAudioCapture } from '../../testing/fake-audio-capture.testing';
import { FakeSpeechApi } from '../../testing/fake-speech-api.testing';
import { speechTesting } from '../../testing/speech.testing';
import { shellBridgeTesting } from '../../testing/shell-bridge.testing';
import { englishTranslation, useEnglish } from '../../testing/translation.testing';
import { BarComponent } from './bar.component';

const HAND_OVER_ID = 'id-1';
const HAND_OVER_PREFIX = '/bar/__handover#';
const RESULT_PREFIX = '/bar/__handover-result?';
const LISTEN_PATH = '/__shell/listen?contract=2';
const SWITCH_TO_LISTEN = '/bar/__switch?to=listen';
const PAST_LISTEN_DELAY_MS = 300;
const FOREIGN_SENTENCE = 'Find the mail from Anna ';
const OWN_SENTENCE = 'Write a letter to Anna ';

const turn: OrderTurn = { orderId: 'o1', state: 'AwaitingAnswer', round: 1, question: 'To whom?', draft: null, attachments: [] };

const roleList = (listen: { state?: string; handover?: boolean } = {}) => ({
  kc: 2,
  type: 'roles',
  self: 'write',
  roles: [
    { role: 'listen', name: 'Auditus', state: listen.state ?? 'answers', handover: listen.handover ?? true },
    { role: 'write', name: 'Dictor', state: 'answers', handover: true },
  ],
});

interface SentHandOver {
  readonly id: string;
  readonly to: string;
  readonly mode: string;
  readonly runs: { readonly origin: string; readonly text: string }[];
}

describe('BarComponent: role recognition and hand-over', () => {
  let fixture: ComponentFixture<BarComponent>;
  let shellWindow: FakeShell;
  let speechApi: FakeSpeechApi;
  let sessionAnswer: SessionState;
  const state = signal<SessionState | null>(null);
  const session = {
    state,
    checkFailed: signal(false),
    signInAtHouse: signal(false),
    refresh: vi.fn(() => {
      state.set(sessionAnswer);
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

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const query = <T extends HTMLElement = HTMLElement>(selector: string): T | null => element().querySelector<T>(selector);
  const field = (): HTMLInputElement => query('#bar-field') as HTMLInputElement;
  const runs = (): readonly { origin: string; text: string }[] =>
    fixture.debugElement.query(By.directive(KcBarFieldDirective)).injector.get(KcBarFieldDirective).runs();

  const settle = async (): Promise<void> => {
    for (let turns = 0; turns < 3; turns++) {
      await new Promise((resolve) => setTimeout(resolve));
      fixture.detectChanges();
    }
  };

  const create = async (withShell: FakeShell = fakeShell()): Promise<void> => {
    shellWindow = withShell;
    fixture = TestBed.createComponent(BarComponent);
    await settle();
  };

  const post = async (data: unknown): Promise<void> => {
    shellWindow.post(data);
    await settle();
  };

  const typeInField = async (text: string): Promise<void> => {
    field().dispatchEvent(beforeInput('insertText', text));
    field().value += text;
    field().dispatchEvent(inputEvent('insertText', text));
    await settle();
  };

  const emptyField = async (): Promise<void> => {
    field().dispatchEvent(beforeInput('deleteContentBackward', null));
    field().value = '';
    field().dispatchEvent(inputEvent('deleteContentBackward', null));
    await settle();
  };

  const pressEnter = async (): Promise<void> => {
    enterKey('keydown');
    enterKey('keyup');
    await settle();
  };

  const enterKey = (type: 'keydown' | 'keyup', repeat = false): void => {
    field().dispatchEvent(new KeyboardEvent(type, { key: 'Enter', bubbles: true, cancelable: true, repeat }));
  };

  const switches = (): string[] => shellWindow.navigations.filter((address) => address.startsWith('/bar/__switch'));

  const answerSpeech = async (text: string): Promise<void> => {
    const request = speechApi.transcriptions.at(-1);
    request?.answer.next({ text, correction: 'corrected' });
    request?.answer.complete();
    await settle();
  };

  const roleButton = (): HTMLButtonElement | null => query<HTMLButtonElement>('button.kc-bar-role-icon');
  const shownRole = (): string =>
    ['listen', 'write', 'conduct'].find((role) => query(`.kc-bar-role-${role}`) !== null) ?? 'none';

  const clickRole = async (): Promise<void> => {
    roleButton()?.click();
    await settle();
  };

  const sentHandOvers = (): SentHandOver[] =>
    shellWindow.navigations
      .filter((address) => address.startsWith(HAND_OVER_PREFIX))
      .map((address) => JSON.parse(decodeURIComponent(address.slice(HAND_OVER_PREFIX.length))) as SentHandOver);

  const answers = (): string[] => shellWindow.navigations.filter((address) => address.startsWith(RESULT_PREFIX));

  const result = (status: 'taken' | 'refused', reason?: string): unknown => ({
    kc: 2,
    type: 'handover-result',
    id: HAND_OVER_ID,
    status,
    ...(reason === undefined ? {} : { reason }),
  });

  const handOver = (changes: Record<string, unknown> = {}): unknown => ({
    kc: 2,
    type: 'handover',
    id: 'in-1',
    from: 'listen',
    mode: 'send',
    provenOnThisPc: true,
    runs: [{ origin: 'Typed', text: 'Write to Zoë 👋' }],
    ...changes,
  });

  const commit = { kc: 2, type: 'handover-commit', id: 'in-1' };

  beforeEach(() => {
    vi.clearAllMocks();
    localStorage.clear();
    state.set(null);
    sessionAnswer = 'SignedIn';
    orders.templates.mockReturnValue(of([]));
    orders.get.mockReturnValue(of({ id: 'o1', state: 'AwaitingAnswer', verbatim: false, turns: [] }));
    llm.get.mockReturnValue(of({ configured: true, modelName: 'm', local: false }));
    posting.post.mockReturnValue(of(turn));
    posting.revise.mockReturnValue(of(turn));
    speechApi = new FakeSpeechApi();
    TestBed.configureTestingModule({
      imports: [BarComponent],
      providers: [
        englishTranslation(),
        ...speechTesting(speechApi),
        { provide: KC_HANDOVER_ID, useValue: () => HAND_OVER_ID },
        shellBridgeTesting(() => shellWindow),
        { provide: AudioCaptureService, useValue: fakeAudioCapture() },
        {
          provide: MicrophoneAccessService,
          useValue: { probe: vi.fn(async (): Promise<MicrophoneProbe> => 'ok'), microphoneGranted: vi.fn(async () => false) },
        },
        { provide: SessionService, useValue: session },
        { provide: OrdersService, useValue: orders },
        { provide: OrderPostingService, useValue: posting },
        { provide: ConversationChannelService, useValue: conversation },
        { provide: WritingModelService, useValue: llm },
        { provide: ShellSignalService, useValue: shell },
        { provide: SpeechSettingsOpenerService, useValue: { open: vi.fn() } },
        { provide: ShellFoldService, useValue: { folded$: new Subject<void>() } },
      ],
    });
    useEnglish();
  });

  afterEach(() => TestBed.resetTestingModule());

  it('shows the theme and language the client shell posts to the bar', async () => {
    await create(fakeShell(2, true, true, true));

    await post({ kc: 2, type: 'appearance', theme: 'dark', language: 'fr' });

    expect(TestBed.inject(ThemeService).theme()).toBe('dark');
    expect(TestBed.inject(LanguageService).language()).toBe('fr');
  });

  describe('in a plain browser', () => {
    it('recognises nothing, offers no role switch and sends as before', async () => {
      await create(fakeShell(null));
      await typeInField(FOREIGN_SENTENCE);

      expect(shownRole()).toBe('write');
      expect(roleButton()).toBeNull();
      await pressEnter();

      expect(posting.post).toHaveBeenCalledTimes(1);
      expect(shellWindow.navigations).toEqual([]);
    });
  });

  describe('listening', () => {
    it('tells the shell after the delay that it listens, never before the ready signal', async () => {
      await create();
      expect(shell.readyIfInShell).toHaveBeenCalled();
      expect(shellWindow.navigations).toEqual([]);

      await new Promise((resolve) => setTimeout(resolve, PAST_LISTEN_DELAY_MS));

      expect(shellWindow.navigations).toEqual([LISTEN_PATH]);
    });
  });

  describe('as the source', () => {
    const ready = async (): Promise<void> => {
      await create();
      await post(roleList());
    };

    it('changes only icon and colour while typing', async () => {
      await ready();
      await typeInField(FOREIGN_SENTENCE);

      expect(shownRole()).toBe('listen');
      expect(roleButton()?.getAttribute('aria-label')).toContain('Auditus');
      expect(sentHandOvers()).toEqual([]);
    });

    it('goes back to its own role when the field is emptied', async () => {
      await ready();
      await typeInField(FOREIGN_SENTENCE);
      await emptyField();

      expect(shownRole()).toBe('write');
      expect(roleButton()).toBeNull();
    });

    it('does not read pasted text', async () => {
      await ready();
      field().dispatchEvent(pasteEvent(FOREIGN_SENTENCE));
      field().value = FOREIGN_SENTENCE;
      field().dispatchEvent(inputEvent('insertFromPaste', null));
      await settle();

      expect(shownRole()).toBe('write');
    });

    it('applies no result while an input method composes', async () => {
      await ready();
      field().dispatchEvent(new CompositionEvent('compositionstart'));
      await typeInField(FOREIGN_SENTENCE);
      expect(shownRole()).toBe('write');

      field().dispatchEvent(new CompositionEvent('compositionend', { data: '' }));
      await settle();

      expect(shownRole()).toBe('listen');
    });

    it('never recognises a role the shell does not report as answering and taking text', async () => {
      await create();
      await post(roleList({ state: 'silent' }));
      await typeInField(FOREIGN_SENTENCE);
      expect(shownRole()).toBe('write');

      await post(roleList({ handover: false }));
      expect(shownRole()).toBe('write');
      expect(roleButton()).toBeNull();
    });

    it('stays while a draft is being revised', async () => {
      await ready();
      await typeInField(OWN_SENTENCE);
      await pressEnter();
      await typeInField(FOREIGN_SENTENCE);

      expect(shownRole()).toBe('write');
      await pressEnter();

      expect(sentHandOvers()).toEqual([]);
      expect(posting.revise).toHaveBeenCalledTimes(1);
    });

    it('stays while files are attached and says at a click why nothing is handed over', async () => {
      await ready();
      fixture.componentInstance.files.set([new File(['x'], 'alt.pdf')]);
      await typeInField(FOREIGN_SENTENCE);
      expect(shownRole()).toBe('write');

      await clickRole();

      expect(sentHandOvers()).toEqual([]);
      expect(query('#bar-handover')?.textContent).toContain('Attached files');
      expect(field().value).toBe(FOREIGN_SENTENCE);
    });

    it('hands nothing over on Enter when files were attached after the role was chosen by click', async () => {
      await ready();
      await typeInField('hello ');
      await clickRole();
      await post(result('refused', 'busy'));
      shellWindow.navigations.length = 0;
      fixture.componentInstance.files.set([new File(['x'], 'alt.pdf')]);
      await settle();
      await pressEnter();

      expect(sentHandOvers()).toEqual([]);
      expect(posting.post).not.toHaveBeenCalled();
      expect(query('#bar-handover')?.textContent).toContain('Attached files');
      expect(field().value).toBe('hello ');
    });

    it('follows a dictated opening with its icon', async () => {
      await ready();
      fixture.componentInstance.onDictated({ text: `${FOREIGN_SENTENCE.trim()}.`, origin: KcBarOrigin.DICTATED, beforeCleanup: null });
      await settle();

      expect(shownRole()).toBe('listen');
    });

    it('offers the click while a recording runs, also with an empty field', async () => {
      await ready();
      fixture.componentInstance.speech.toggle();
      await settle();

      expect(fixture.componentInstance.speech.phase()).toBe('recording');
      expect(roleButton()).not.toBeNull();
    });

    it('hands over on Enter, keeps the text until it is taken and then empties the field', async () => {
      await ready();
      await typeInField(FOREIGN_SENTENCE);
      await pressEnter();

      expect(posting.post).not.toHaveBeenCalled();
      expect(sentHandOvers()).toEqual([
        { id: HAND_OVER_ID, to: 'listen', mode: 'send', runs: [{ origin: 'Typed', text: FOREIGN_SENTENCE }] },
      ]);
      expect(field().value).toBe(FOREIGN_SENTENCE);
      expect((query('.kc-bar-send') as HTMLButtonElement).disabled || query('.kc-bar-send')?.getAttribute('aria-disabled') === 'true').toBe(true);

      await post(result('taken'));

      expect(field().value).toBe('');
      expect(shownRole()).toBe('write');
    });

    it('keeps the text and shows why when the hand-over is refused', async () => {
      await ready();
      await typeInField(FOREIGN_SENTENCE);
      await pressEnter();
      await post(result('refused', 'busy'));

      expect(field().value).toBe(FOREIGN_SENTENCE);
      const detail = 'Auditus is busy right now, so your text stays here.';
      expect(query('#bar-handover')?.getAttribute('title')).toBe(detail);
      expect(query('#bar-handover .sr-only')?.textContent).toBe(detail);
      expect(query('#bar-handover [aria-hidden="true"]')?.textContent).toBe('App is busy.');
      expect(runs()).toEqual([{ origin: KcBarOrigin.TYPED, text: FOREIGN_SENTENCE }]);

      await typeInField('x');
      expect(query('#bar-handover')).toBeNull();
    });

    it('moves the text to the next role at a click on the icon', async () => {
      await ready();
      await typeInField('hello ');
      await clickRole();

      expect(sentHandOvers().map((sent) => [sent.to, sent.mode])).toEqual([['listen', 'move']]);
      expect(shownRole()).toBe('listen');
    });

    it('keeps the clicked role, so that a second click pins the own role over the guess', async () => {
      await ready();
      await typeInField(FOREIGN_SENTENCE);
      await clickRole();

      expect(shownRole()).toBe('write');
      expect(sentHandOvers()).toEqual([]);
      await pressEnter();

      expect(sentHandOvers()).toEqual([]);
      expect(posting.post).toHaveBeenCalledTimes(1);
    });

    it('forgets the clicked role once the field is empty', async () => {
      await ready();
      await typeInField(FOREIGN_SENTENCE);
      await clickRole();
      await emptyField();
      await typeInField(FOREIGN_SENTENCE);

      expect(shownRole()).toBe('listen');
    });

    it('can move a text while a draft is being revised, and the draft stays', async () => {
      await ready();
      await typeInField(OWN_SENTENCE);
      await pressEnter();
      await typeInField('hello ');
      await clickRole();
      await post(result('taken'));

      expect(sentHandOvers().map((sent) => sent.mode)).toEqual(['move']);
      expect(fixture.componentInstance.orderId()).toBe('o1');
      expect(field().value).toBe('');
    });
  });

  describe('in a shell that switches the role', () => {
    const ready = async (listen: { state?: string; handover?: boolean } = {}): Promise<void> => {
      await create(fakeShell(2, true, true));
      await post(roleList(listen));
    };

    it('takes a bare app name for the answer while an order is open, instead of switching', async () => {
      await ready();
      await typeInField(OWN_SENTENCE);
      await pressEnter();

      await typeInField('Auditus');
      await pressEnter();

      expect(switches()).toEqual([]);
      expect(posting.revise).toHaveBeenCalledTimes(1);
    });

    it('switches at a bare app name while nothing is open', async () => {
      await ready();

      await typeInField('Auditus');
      await pressEnter();

      expect(switches()).toEqual([SWITCH_TO_LISTEN]);
      expect(posting.post).not.toHaveBeenCalled();
    });

    it('switches with a click on an empty field and pins nothing', async () => {
      await ready();
      await clickRole();

      expect(switches()).toEqual([SWITCH_TO_LISTEN]);
      expect(sentHandOvers()).toEqual([]);
      expect(shownRole()).toBe('write');

      await typeInField(OWN_SENTENCE);
      await pressEnter();

      expect(sentHandOvers()).toEqual([]);
      expect(posting.post).toHaveBeenCalledTimes(1);
    });

    it('switches with an empty field while a draft is open', async () => {
      await ready();
      await typeInField(OWN_SENTENCE);
      await pressEnter();
      expect(posting.post).toHaveBeenCalledTimes(1);

      await clickRole();

      expect(switches()).toEqual([SWITCH_TO_LISTEN]);
    });

    it('switches with an empty field while an order runs', async () => {
      await ready();
      fixture.componentInstance.busy.set(true);
      await settle();

      await clickRole();

      expect(switches()).toEqual([SWITCH_TO_LISTEN]);
    });

    it.each([
      ['an order runs', (): void => fixture.componentInstance.busy.set(true)],
      ['a question is open', (): void => fixture.componentInstance.awaitingConsent.set({} as never)],
    ])('switches and leaves the text here while %s', async (_case, hold) => {
      await ready();
      await typeInField(FOREIGN_SENTENCE);
      hold();
      fixture.componentInstance.files.set([new File(['x'], 'alt.pdf')]);
      await settle();

      await clickRole();

      expect(switches()).toEqual([SWITCH_TO_LISTEN]);
      expect(sentHandOvers()).toEqual([]);
      expect(query('#bar-handover')).toBeNull();
      expect(fixture.componentInstance.text()).toBe(FOREIGN_SENTENCE);
    });

    it('offers no click while an order runs and the microphone is open', async () => {
      await ready();
      fixture.componentInstance.busy.set(true);
      fixture.componentInstance.speech.toggle();
      await settle();
      expect(fixture.componentInstance.speech.phase()).toBe('recording');

      await clickRole();

      expect(switches()).toEqual([]);
    });

    it('switches with an empty field and keeps attached files without a notice', async () => {
      await ready();
      fixture.componentInstance.files.set([new File(['x'], 'alt.pdf')]);
      await settle();

      await clickRole();

      expect(switches()).toEqual([SWITCH_TO_LISTEN]);
      expect(query('#bar-handover')).toBeNull();
      expect(fixture.componentInstance.files().length).toBe(1);
    });

    it('takes a field of spaces for empty', async () => {
      await ready();
      await typeInField('   ');
      await clickRole();

      expect(switches()).toEqual([SWITCH_TO_LISTEN]);
      expect(sentHandOvers()).toEqual([]);
    });

    it('still moves a text with the click', async () => {
      await ready();
      await typeInField('hello ');

      await clickRole();

      expect(sentHandOvers().map((sent) => [sent.to, sent.mode])).toEqual([['listen', 'move']]);
      expect(switches()).toEqual([]);
    });

    it('switches to a role that takes no text and leaves the text and the files here', async () => {
      await ready({ handover: false });
      fixture.componentInstance.files.set([new File(['x'], 'alt.pdf')]);
      await typeInField(FOREIGN_SENTENCE);

      await clickRole();

      expect(switches()).toEqual([SWITCH_TO_LISTEN]);
      expect(sentHandOvers()).toEqual([]);
      expect(query('#bar-handover')).toBeNull();
      expect(field().value).toBe(FOREIGN_SENTENCE);
      expect(shownRole()).toBe('write');
    });

    it('switches after a recording that brought no words', async () => {
      await ready();
      fixture.componentInstance.speech.toggle();
      await settle();

      await clickRole();
      await answerSpeech('');

      expect(switches()).toEqual([SWITCH_TO_LISTEN]);
      expect(shownRole()).toBe('write');
    });

    it('says why the shell did not switch', async () => {
      await ready();
      await clickRole();

      await post({ kc: 2, type: 'switch-result', to: 'listen', status: 'failed', reason: 'unavailable' });

      expect(query('#bar-handover')?.textContent).toContain('Auditus');
    });

    it('shows why the shell did not switch also without a session', async () => {
      sessionAnswer = 'SignedOut';
      await ready();
      await clickRole();
      expect(switches()).toEqual([SWITCH_TO_LISTEN]);

      await post({ kc: 2, type: 'switch-result', to: 'listen', status: 'failed', reason: 'unavailable' });

      expect(query('#bar-handover')?.textContent).toContain('Auditus');
    });

    it('does not switch past a dictation that is still being transcribed, with files attached', async () => {
      await ready();
      fixture.componentInstance.files.set([new File(['x'], 'alt.pdf')]);
      fixture.componentInstance.speech.toggle();
      await settle();
      fixture.componentInstance.speech.toggle();
      await settle();
      expect(fixture.componentInstance.speech.phase()).toBe('sending');

      await clickRole();

      expect(switches()).toEqual([]);
      expect(sentHandOvers()).toEqual([]);
      expect(query('#bar-handover')?.textContent).toContain('Attached files');
    });

    it('goes to the next app from an empty field when three answer', async () => {
      await create(fakeShell(2, true, true));
      const list = roleList();
      await post({ ...list, roles: [...list.roles, { role: 'conduct', name: 'Ratio', state: 'answers', handover: true }] });

      await clickRole();
      await clickRole();

      expect(switches()).toEqual([SWITCH_TO_LISTEN, SWITCH_TO_LISTEN]);
    });

    it('offers no click while the other app does not answer', async () => {
      await ready({ state: 'silent' });

      expect(roleButton()).toBeNull();
    });
  });

  describe('as the target', () => {
    const ready = async (): Promise<void> => {
      await create();
      await post(roleList());
    };

    const answerOf = (address: string): URLSearchParams => new URLSearchParams(address.slice(RESULT_PREFIX.length));

    it('answers taken at once and changes nothing before the commit', async () => {
      await ready();
      await post(handOver());

      expect(answerOf(answers()[0]).get('status')).toBe('taken');
      expect(field().value).toBe('');
      expect(posting.post).not.toHaveBeenCalled();
    });

    it('sends a committed text as a new order and leaves an open draft', async () => {
      await ready();
      await typeInField(OWN_SENTENCE);
      await pressEnter();
      posting.post.mockClear();
      const answer = new Subject<OrderTurn>();
      posting.post.mockReturnValue(answer);

      await post(handOver());
      await post(commit);
      expect(field().value).toBe('Write to Zoë 👋');
      answer.next(turn);
      answer.complete();
      await settle();

      expect(posting.post).toHaveBeenCalledWith(expect.objectContaining({ text: 'Write to Zoë 👋', files: [] }));
      expect(posting.revise).not.toHaveBeenCalled();
      expect(field().value).toBe('');
    });

    it('only puts a moved text into the field, with its origins, and does not send it back', async () => {
      await ready();
      await post(
        handOver({
          mode: 'move',
          runs: [
            { origin: 'Dictated', text: FOREIGN_SENTENCE },
            { origin: 'Foreign', text: 'now' },
          ],
        }),
      );
      await post(commit);

      expect(posting.post).not.toHaveBeenCalled();
      expect(field().value).toBe(`${FOREIGN_SENTENCE}now`);
      expect(runs()).toEqual([
        { origin: KcBarOrigin.DICTATED, text: FOREIGN_SENTENCE },
        { origin: KcBarOrigin.FOREIGN, text: 'now' },
      ]);
      expect(shownRole()).toBe('write');
      await pressEnter();
      expect(sentHandOvers()).toEqual([]);
      expect(posting.post).toHaveBeenCalledTimes(1);
    });

    it('never sends a text that is not proven to come from this PC, and marks it as foreign', async () => {
      await ready();
      await post(handOver({ provenOnThisPc: false }));
      await post(commit);

      expect(posting.post).not.toHaveBeenCalled();
      expect(field().value).toBe('Write to Zoë 👋');
      expect(runs()).toEqual([{ origin: KcBarOrigin.FOREIGN, text: 'Write to Zoë 👋' }]);
      expect(query('#bar-handover')?.textContent).toContain('press Enter');
    });

    it('turns line breaks into spaces, because the field is one line', async () => {
      await ready();
      await post(handOver({ mode: 'move', runs: [{ origin: 'Typed', text: 'Dear Anna,\r\nthanks\nBo' }] }));
      await post(commit);

      expect(field().value).toBe('Dear Anna, thanks Bo');
      expect(runs()).toEqual([{ origin: KcBarOrigin.TYPED, text: 'Dear Anna, thanks Bo' }]);
    });

    const refusals: [string, () => Promise<void>, unknown, string][] = [
      ['unsent own text', async () => typeInField('mine'), handOver(), 'busy'],
      ['unsent own text also for move', async () => typeInField('mine'), handOver({ mode: 'move' }), 'busy'],
      [
        'attached files',
        async () => {
          fixture.componentInstance.files.set([new File(['x'], 'alt.pdf')]);
          await settle();
        },
        handOver(),
        'busy',
      ],
      [
        'a running order',
        async () => {
          posting.post.mockReturnValue(new Subject<OrderTurn>());
          await typeInField(OWN_SENTENCE);
          await pressEnter();
        },
        handOver(),
        'busy',
      ],
      ['a text above the limit', async () => undefined, handOver({ runs: [{ origin: 'Typed', text: 'a'.repeat(20001) }] }), 'too-long'],
    ];

    for (const [name, arrange, message, reason] of refusals) {
      it(`refuses for ${name} with ${reason} and changes nothing`, async () => {
        await ready();
        await arrange();
        const before = field().value;

        await post(message);
        await post(commit);

        expect(answerOf(answers()[0]).get('reason')).toBe(reason);
        expect(field().value).toBe(before);
      });
    }

    it('takes a text of exactly the limit', async () => {
      await ready();
      await post(handOver({ mode: 'move', runs: [{ origin: 'Typed', text: 'a'.repeat(20000) }] }));
      await post(commit);

      expect(field().value.length).toBe(20000);
    });

    it('sends a text that arrived only when Enter is let go', async () => {
      await create();
      await post(handOver({ mode: 'move' }));
      await post(commit);

      enterKey('keydown');
      await settle();
      expect(posting.post).not.toHaveBeenCalled();

      enterKey('keyup');
      await settle();
      expect(posting.post).toHaveBeenCalledTimes(1);
    });

    it('never sends for an Enter that was still held down from the other bar', async () => {
      await create();
      await post(handOver({ mode: 'move' }));
      await post(commit);

      enterKey('keydown');
      enterKey('keydown', true);
      enterKey('keyup');
      await settle();

      expect(posting.post).not.toHaveBeenCalled();
    });

    it('cuts a dictation at the limit without splitting a character', async () => {
      await create();
      fixture.componentInstance.onDictated({ text: `${'a'.repeat(19999)}👋`, origin: KcBarOrigin.DICTATED, beforeCleanup: null });
      await settle();

      expect(fixture.componentInstance.text()).toBe('a'.repeat(19999));
    });

    it('refuses with signed-out without a session', async () => {
      sessionAnswer = 'SignedOut';
      await create();
      await post(handOver());

      expect(answerOf(answers()[0]).get('reason')).toBe('signed-out');
    });

    it('refuses a send with not-ready until it knows the writing model', async () => {
      llm.get.mockReturnValue(new Subject());
      await create();
      await post(handOver());

      expect(answerOf(answers()[0]).get('reason')).toBe('not-ready');
    });
  });
});
