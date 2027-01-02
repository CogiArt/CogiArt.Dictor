// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The input bar in the bar dock of a plain browser (docked): it is the one input of the page, so everything the input of a page offered
 * for a new order and for the next message of an open one is proven here, together with what the bar tells the page of its document.
 */
import { HttpErrorResponse } from '@angular/common/http';
import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { KcLinkedSignInService, KcShellSignOutService, KcSignInPhase } from '@cogiart/common/auth';
import { KcBarDockComponent, KcBarDockContentDirective, KcBarFieldDirective } from '@cogiart/common/bar';
import { KC_FRAME_OUTSIDE, KC_SECTIONS_CONFIG, kcUnsavedInputGuard, KcFrameAction, KcFrameOutside, KcOuterBarComponent } from '@cogiart/common/frame';
import { beforeInput, inputEvent, pasteEvent } from '@cogiart/common/bar/testing/input-events.testing';
import { kcReportUnsavedInput, KcUnsavedInputService } from '@cogiart/common/core';
import { SpeechOutputController, SpeechStatus } from '@cogiart/common/speech';
import { AudioCaptureService } from '@cogiart/common/speech/media/audio-capture.service';
import { MicrophoneAccessService } from '@cogiart/common/speech/media/microphone-access.service';
import { MicrophoneProbe } from '@cogiart/common/speech/shared/microphone-probe.type';
import { TranslateService } from '@ngx-translate/core';
import { of, Subject, throwError } from 'rxjs';
import { DockedBarService } from '../../application/bar/docked-bar.service';
import { OrderChangesService } from '../../application/orders/order-changes.service';
import { OrderFocusService } from '../../application/orders/order-focus.service';
import { OrderPostingService } from '../../application/orders/order-posting.service';
import { OrdersService } from '../../application/orders/orders.service';
import { SessionService } from '../../application/session/session.service';
import { WritingModelService } from '../../application/settings/writing-model.service';
import { ShellSignalService } from '../../application/shell/shell-signal.service';
import { OWNER_TEXT_MAX_LENGTH } from '../../domain/constants/order-limits.constants';
import { DocumentTemplate } from '../../domain/models/orders/document-template.interface';
import { OrderDetail } from '../../domain/models/orders/order-detail.interface';
import { OrderTurn } from '../../domain/models/orders/order-turn.interface';
import { fakeAudioCapture } from '../../testing/fake-audio-capture.testing';
import { FakeSpeechApi } from '../../testing/fake-speech-api.testing';
import { speechTesting } from '../../testing/speech.testing';
import { englishTranslation, useEnglish } from '../../testing/translation.testing';
import { BarComponent } from './bar.component';

const TALK_MODE_STORAGE_KEY = 'dictor.talk-mode';
const HELD_LONG_ENOUGH_MS = 350;

const turn: OrderTurn = { orderId: 'o1', state: 'AwaitingAnswer', round: 1, question: 'An wen?', draft: null, attachments: [] };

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

const template = (key: string, verbatimAllowed: boolean) => ({ key, nameKey: `templates.${key}.name`, verbatimAllowed }) as unknown as DocumentTemplate;

const englishText = (key: string, params?: object): string => TestBed.inject(TranslateService).instant(key, params);

const fileOf = (name: string, size = 3): File => {
  const file = new File(['abc'], name);
  Object.defineProperty(file, 'size', { value: size });
  return file;
};

/** The frame the page below is shown in; set by the tests of the bar drawn by a frame. */
let frameOutside: KcFrameOutside;

@Component({
  providers: [{ provide: KC_FRAME_OUTSIDE, useFactory: () => frameOutside }],
  imports: [KcBarDockComponent, KcBarDockContentDirective, BarComponent],
  template: `<kc-bar-dock role="write" roleName="Dictor"><app-bar *kcBarDockContent [docked]="true" /></kc-bar-dock>`,
})
class DockedPageComponent {}

/** A page that holds begun input, as the order page does with a begun revision. */
@Component({ template: '' })
class BegunPageComponent {
  constructor() {
    kcReportUnsavedInput({ input: () => true });
  }
}

@Component({ template: '' })
class OtherPageComponent {}

describe('BarComponent in the bar dock', () => {
  let fixture: ComponentFixture<BarComponent>;
  let speechApi: FakeSpeechApi;
  let capture: ReturnType<typeof fakeAudioCapture>;
  let configured: boolean;
  let probe: MicrophoneProbe;
  const orders = { templates: vi.fn(), get: vi.fn() };
  const posting = { post: vi.fn(), revise: vi.fn(), touchedElsewhere: of<string>() };
  const shell = {
    sent: vi.fn(),
    readyIfInShell: vi.fn(),
    dragIfInShell: vi.fn(),
    close: vi.fn(),
    escape: vi.fn(),
    login: vi.fn(),
    inShellWindow: () => false,
  };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const query = <T extends Element = HTMLElement>(selector: string): T | null => element().querySelector<T>(selector);
  const field = (): HTMLTextAreaElement => query<HTMLTextAreaElement>('#bar-field')!;

  const settle = async (): Promise<void> => {
    await fixture.whenStable();
    fixture.detectChanges();
  };

  const create = async (inputs: { locked?: boolean } = {}): Promise<void> => {
    fixture = TestBed.createComponent(BarComponent);
    fixture.componentRef.setInput('docked', true);
    fixture.componentRef.setInput('locked', inputs.locked ?? false);
    document.body.appendChild(fixture.nativeElement);
    fixture.detectChanges();
    await settle();
  };

  const type = (text: string): void => {
    field().dispatchEvent(beforeInput('insertText', text));
    field().value += text;
    field().dispatchEvent(inputEvent('insertText', text));
    fixture.detectChanges();
  };

  const enter = (init: KeyboardEventInit = {}): KeyboardEvent => {
    const event = new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true, ...init });
    field().dispatchEvent(event);
    fixture.detectChanges();
    return event;
  };

  const pick = async (...files: File[]): Promise<void> => {
    const picker = query<HTMLInputElement>('#bar-attach-picker')!;
    Object.defineProperty(picker, 'files', { value: files, configurable: true });
    picker.dispatchEvent(new Event('change'));
    await settle();
  };

  const chips = (): string[] => [...element().querySelectorAll('.kc-bar-chip')].map((chip) => chip.textContent!.replace(/\s+/g, ' ').trim());
  const verbatimSwitch = (): HTMLInputElement => query<HTMLInputElement>('#bar-verbatim')!;

  const holdSpace = async (target: Element = field()): Promise<void> => {
    target.dispatchEvent(new KeyboardEvent('keydown', { key: ' ', bubbles: true, cancelable: true }));
    await new Promise((resolve) => setTimeout(resolve, HELD_LONG_ENOUGH_MS));
  };

  const dictate = async (text: string, correction: 'corrected' | 'uncorrected-timeout'): Promise<void> => {
    await holdSpace();
    await new Promise((resolve) => setTimeout(resolve, HELD_LONG_ENOUGH_MS));
    document.dispatchEvent(new KeyboardEvent('keyup', { key: ' ' }));
    await new Promise((resolve) => setTimeout(resolve));
    speechApi.transcriptions.at(-1)!.answer.next({ text, correction });
    speechApi.transcriptions.at(-1)!.answer.complete();
    await settle();
  };

  beforeEach(() => {
    vi.clearAllMocks();
    localStorage.clear();
    configured = true;
    probe = 'ok';
    orders.templates.mockReturnValue(of([template('letter', true), template('offer', false), template('note', true)]));
    orders.get.mockReturnValue(of(orderOf()));
    posting.post.mockReturnValue(of(turn));
    posting.revise.mockReturnValue(of({ ...turn, round: 2 }));
    speechApi = new FakeSpeechApi();
    capture = fakeAudioCapture();
    TestBed.configureTestingModule({
      imports: [BarComponent],
      providers: [
        provideRouter([]),
        englishTranslation(),
        ...speechTesting(speechApi),
        { provide: AudioCaptureService, useValue: capture },
        { provide: MicrophoneAccessService, useValue: { probe: vi.fn(async () => probe), microphoneGranted: vi.fn(async () => false) } },
        { provide: SessionService, useValue: { state: signal('SignedIn'), checkFailed: signal(false), signInAtHouse: signal(false), serverMode: signal(false), refresh: () => of('SignedIn') } },
        { provide: KcLinkedSignInService, useValue: { takesPart: () => false, sourceName: () => null, connection: () => null, phase: signal(KcSignInPhase.IDLE) } },
        { provide: KcShellSignOutService, useValue: { holding: signal(false), keptSignedOut: signal(false) } },
        { provide: OrdersService, useValue: orders },
        { provide: OrderPostingService, useValue: posting },
        { provide: WritingModelService, useValue: { get: () => of({ configured, modelName: 'qwen3', local: true }) } },
        { provide: ShellSignalService, useValue: shell },
        { provide: KC_SECTIONS_CONFIG, useValue: {} },
      ],
    });
    useEnglish();
    vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
  });

  afterEach(() => {
    fixture.nativeElement.remove();
    TestBed.resetTestingModule();
    localStorage.clear();
  });

  it('has sent the sentence before the page asks, and keeps the page when the owner stays', async () => {
    const router = TestBed.inject(Router);
    vi.mocked(router.navigate).mockRestore();
    router.resetConfig([
      { path: 'orders/:id', component: BegunPageComponent, canDeactivate: [kcUnsavedInputGuard] },
      { path: 'w', component: OtherPageComponent },
    ]);
    await RouterTestingHarness.create('/orders/o1');
    await create();

    type('An Frau Muster');
    enter();
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();

    expect(document.body.querySelector('.modal')).not.toBeNull();
    expect(posting.post.mock.calls[0][0].text).toBe('An Frau Muster');
    expect(field().value).toBe('');
    document.body.querySelector<HTMLElement>('.modal .btn-close, .modal .cancel-btn, .modal button')!.click();
    await new Promise((resolve) => setTimeout(resolve));
    expect(router.url).toBe('/orders/o1');
    document.body.querySelectorAll('ngb-modal-window, ngb-modal-backdrop').forEach((node) => node.remove());
  });

  it('is a field of several lines with grip and fold, without the chat command and without taking the focus or touching the window', async () => {
    await create();

    expect(field().tagName).toBe('TEXTAREA');
    expect(field().maxLength).toBe(OWNER_TEXT_MAX_LENGTH);
    expect(query('.kc-bar-grip')).not.toBeNull();
    expect(query('.kc-bar-fold')).not.toBeNull();
    expect(query('.kc-bar-conversation')).toBeNull();
    expect(document.activeElement).not.toBe(field());
    expect(document.documentElement.classList.contains('dictor-bar-page')).toBe(false);
    expect(shell.readyIfInShell).not.toHaveBeenCalled();
  });

  it('sends a model order without a template on Enter and on Ctrl+Enter, leaves Shift+Enter to the line break and sends no empty text', async () => {
    await create();
    enter();
    enter({ ctrlKey: true });
    expect(posting.post).not.toHaveBeenCalled();

    type('Mach mir eine Offerte');
    expect(enter({ shiftKey: true }).defaultPrevented).toBe(false);
    expect(posting.post).not.toHaveBeenCalled();
    enter();
    await settle();
    type('Noch etwas');
    enter({ ctrlKey: true });
    await settle();

    expect(posting.post).toHaveBeenCalledExactlyOnceWith({ text: 'Mach mir eine Offerte', verbatim: false, templateKey: null, files: [] });
    expect(posting.revise).toHaveBeenCalledExactlyOnceWith('o1', 'Noch etwas', [], false);
  });

  it('sends on Ctrl+Enter', async () => {
    await create();
    type('Kurz');

    enter({ ctrlKey: true });

    expect(posting.post).toHaveBeenCalledOnce();
  });

  it('offers the switch for the text as written, then only the formats that allow it, and sends the chosen one', async () => {
    await create();
    expect(verbatimSwitch().checked).toBe(false);
    expect(query('#bar-format')).toBeNull();

    verbatimSwitch().click();
    await settle();
    const format = query<HTMLSelectElement>('#bar-format')!;
    expect([...format.options].map((option) => option.value)).toEqual(['letter', 'note']);
    format.value = 'note';
    format.dispatchEvent(new Event('change'));
    type('# Notiz');
    enter();

    expect(posting.post).toHaveBeenCalledWith({ text: '# Notiz', verbatim: true, templateKey: 'note', files: [] });
  });

  it('takes every text as written while no model is set up, with the switch on and locked', async () => {
    configured = false;
    await create();

    expect(verbatimSwitch().checked).toBe(true);
    expect(verbatimSwitch().disabled).toBe(true);
    expect(query<HTMLButtonElement>('#bar-attach')!.disabled).toBe(true);
    type('Text');
    enter();

    expect(posting.post).toHaveBeenCalledWith({ text: 'Text', verbatim: true, templateKey: 'letter', files: [] });
  });

  it('lists attached files with name and size, removes one and sends the rest with the order', async () => {
    await create();
    const offer = fileOf('offerte.pdf', 2048);
    const notes = fileOf('notizen.md');
    await pick(offer, notes);
    expect(chips()).toHaveLength(2);
    expect(chips()[0]).toContain('offerte.pdf');
    expect(chips()[0]).toContain('2 KB');

    element().querySelectorAll<HTMLButtonElement>('.kc-bar-item-remove')[1].click();
    await settle();
    type('Siehe Anhang');
    enter();
    await settle();

    expect(posting.post).toHaveBeenCalledWith({ text: 'Siehe Anhang', verbatim: false, templateKey: null, files: [offer] });
    expect(chips()).toEqual([]);
  });

  it('refuses a file of the wrong type in its line with the name, and takes dropped files without opening them', async () => {
    await create();
    await pick(fileOf('bild.png'));
    expect(query('#bar-attach-error')?.textContent).toContain('bild.png');

    const drop = new Event('drop', { bubbles: true, cancelable: true });
    Object.defineProperty(drop, 'dataTransfer', { value: { types: ['Files'], files: [fileOf('brief.docx')] } });
    element().dispatchEvent(drop);
    await settle();

    expect(drop.defaultPrevented).toBe(true);
    expect(chips()[0]).toContain('brief.docx');
  });

  it('takes attached files away and says why when the text is to be taken as written', async () => {
    await create();
    await pick(fileOf('offerte.pdf'));

    verbatimSwitch().click();
    await settle();

    expect(chips()).toEqual([]);
    expect(query('#bar-attach-error')?.textContent).toContain('Attachments need a model');
    expect(query<HTMLButtonElement>('#bar-attach')!.disabled).toBe(true);
  });

  it('shows the order the page shows, hides the switch there and lets it go when the drafts release it', async () => {
    orders.get.mockReturnValue(of(orderOf({ state: 'Open', verbatim: true })));
    await create();

    TestBed.inject(OrderFocusService).showHere('o1');
    await settle();
    expect(field().placeholder).toBe('New text for: Offerte');
    expect(query('#bar-options')).toBeNull();
    type('Neuer Text');
    enter();
    await settle();
    expect(posting.revise).toHaveBeenCalledWith('o1', 'Neuer Text', [], false);

    TestBed.inject(OrderFocusService).release();
    await settle();
    type('Ganz neu');
    enter();

    expect(posting.post).toHaveBeenCalledWith({ text: 'Ganz neu', verbatim: false, templateKey: null, files: [] });
  });

  it('asks once before values typed in for placeholders go to the model, then sends the same text with the consent', async () => {
    orders.get.mockReturnValue(of(orderOf({ state: 'Open' })));
    await create();
    TestBed.inject(OrderFocusService).showHere('o1');
    await settle();
    posting.revise.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'insertedValuesConfirm' } })));
    type('Kürzer bitte');
    enter();
    await settle();

    query<HTMLButtonElement>('#inserted-values-confirm')!.click();
    await settle();

    expect(posting.revise).toHaveBeenNthCalledWith(2, 'o1', 'Kürzer bitte', [], true);
  });

  it('reads the question of Dictor, tells the page and opens the conversation, without a signal to a window', async () => {
    await create();
    const voice = TestBed.inject(SpeechOutputController);
    const prepare = vi.spyOn(voice, 'prepare');
    const answer = vi.spyOn(voice, 'answer');
    const changed = vi.fn();
    const accepted = vi.fn();
    TestBed.inject(OrderChangesService).changed.subscribe(changed);
    TestBed.inject(DockedBarService).accepted.subscribe(accepted);
    type('Mach mir eine Offerte');

    enter();
    await settle();

    expect(prepare).toHaveBeenCalledOnce();
    expect(answer.mock.calls.map(([event]) => event)).toEqual([{ kind: 'begin' }, { kind: 'text', text: 'An wen?' }, { kind: 'end' }]);
    expect(changed).toHaveBeenCalledOnce();
    expect(accepted).toHaveBeenCalledExactlyOnceWith(turn);
    expect(TestBed.inject(Router).navigate).toHaveBeenCalledWith(['/w'], { queryParams: { order: 'o1' } });
    expect(shell.sent).not.toHaveBeenCalled();
    expect(field().value).toBe('');
  });

  it('shows the progress while Dictor works and keeps the text of a refused order with the reason', async () => {
    const answer = new Subject<OrderTurn>();
    posting.post.mockReturnValue(answer);
    await create();
    type('Mach mir eine Offerte');
    enter();
    expect(query('#bar-progress')?.textContent).toContain('Dictor is working');
    expect(TestBed.inject(DockedBarService).busy()).toBe(true);
    expect(query<HTMLButtonElement>('.kc-bar-fold')!.disabled).toBe(true);

    answer.error(new Error('refused'));
    await settle();

    expect(field().value).toBe('Mach mir eine Offerte');
    expect(query('.kc-bar-status-below #bar-error')).not.toBeNull();
    expect(query('.kc-bar-row #bar-error')).toBeNull();
    expect(TestBed.inject(DockedBarService).busy()).toBe(false);
  });

  it('counts its text and its files as unsaved, so a reload asks first', async () => {
    await create();
    const unsaved = TestBed.inject(KcUnsavedInputService);
    expect(unsaved.state()).toBeNull();

    await pick(fileOf('alt.pdf'));

    expect(unsaved.state()).toBe('input');
  });

  it('shows where the text goes while there is something to send away from the drafts and the answer window', async () => {
    await create();
    expect(query('app-order-privacy')).toBeNull();

    type('Text');

    expect(query('app-order-privacy #window-privacy')?.textContent).toContain('qwen3');
  });

  describe('dictation', () => {
    beforeEach(() => localStorage.setItem(TALK_MODE_STORAGE_KEY, 'on'));

    it('talks while the space bar is held and puts the text into the field without sending it', async () => {
      await create();

      await dictate('Offerte an die Muster AG', 'corrected');

      expect(field().value).toBe('Offerte an die Muster AG');
      expect(posting.post).not.toHaveBeenCalled();
      expect(query('#bar-uncorrected-hint')).toBeNull();
    });

    it('cuts a long dictation at the limit and says why a text came back uncorrected', async () => {
      await create();

      await dictate('a'.repeat(OWNER_TEXT_MAX_LENGTH + 10), 'uncorrected-timeout');

      expect(field().value).toHaveLength(OWNER_TEXT_MAX_LENGTH);
      expect(query('#bar-uncorrected-hint')?.textContent).toContain('uncorrected');
      expect(fixture.debugElement.query(By.directive(KcBarFieldDirective)).injector.get(KcBarFieldDirective).runs()[0].origin).toBe('Dictated');
    });

    it('talks nothing while the dock is folded', async () => {
      await create({ locked: true });

      await holdSpace(document.body);

      expect(capture.start).not.toHaveBeenCalled();
    });

    it('leaves Space to another control of the page', async () => {
      await create();
      const other = document.body.appendChild(document.createElement('button'));

      await holdSpace(other);
      other.remove();

      expect(capture.start).not.toHaveBeenCalled();
    });

    it.each([
      ['a cloud service waits for consent', { engine: 'CloudStt', ready: false, reason: null, chosenModel: 'Ready', cloudConsentNeeded: true }],
      ['no local service is chosen', { engine: 'LocalStt', ready: false, reason: 'NoLocalService', chosenModel: 'NotNeeded' }],
      ['the local service does not answer', { engine: 'LocalStt', ready: false, reason: 'Unreachable', chosenModel: 'NotNeeded' }],
    ])('records nothing and shows the way to the settings while %s', async (_name, status) => {
      speechApi.statusValue = status as SpeechStatus;
      await create();

      await holdSpace(document.body);

      expect(capture.start).not.toHaveBeenCalled();
      expect(query('kc-speech-local-unreachable-hint')).not.toBeNull();
    });
  });

  it('keeps the talk mode off and says why when the microphone is refused', async () => {
    probe = 'denied';
    await create();

    query<HTMLButtonElement>('.kc-bar-microphone')!.click();
    await settle();

    expect(localStorage.getItem(TALK_MODE_STORAGE_KEY)).not.toBe('on');
    expect(query('.kc-bar-speech-message')?.textContent?.trim()).not.toBe('');
  });

  describe('with the bar drawn by a frame', () => {
    const state = signal<object | null>(null);
    const handlers = new Set<(action: KcFrameAction) => void>();
    const outside = {
      othersUnsaved: () => false,
      bar: (next: object | null) => state.set(next),
      onAction: (handler: (action: KcFrameAction) => void) => {
        handlers.add(handler);
        return () => handlers.delete(handler);
      },
    } as unknown as KcFrameOutside;
    let page: ComponentFixture<DockedPageComponent>;
    let frame: ComponentFixture<KcOuterBarComponent>;

    const round = async (): Promise<void> => {
      for (let turns = 0; turns < 3; turns++) {
        await page.whenStable();
        page.detectChanges();
        TestBed.tick();
        frame.componentRef.setInput('app', 'dictor');
        frame.componentRef.setInput('state', state());
        frame.detectChanges();
      }
    };
    const framed = (): HTMLTextAreaElement => (frame.nativeElement as HTMLElement).querySelector('textarea')!;
    const own = <T extends Element = HTMLElement>(selector: string): T | null => (page.nativeElement as HTMLElement).querySelector<T>(selector);

    beforeEach(async () => {
      state.set(null);
      handlers.clear();
      frameOutside = outside;
      page = TestBed.createComponent(DockedPageComponent);
      document.body.appendChild(page.nativeElement);
      frame = TestBed.createComponent(KcOuterBarComponent);
      frame.componentInstance.asked.subscribe((command) => handlers.forEach((handler) => handler({ type: 'bar', command })));
      await round();
    });

    afterEach(() => (page?.nativeElement as HTMLElement | undefined)?.remove());

    it('keeps its own controls in the page while the row and the field step aside', () => {
      expect(own('kc-bar')!.classList).toContain('kc-bar-remote');
      expect(own('app-bar-attachments')).not.toBeNull();
      expect(framed().getAttribute('aria-label') ?? framed().placeholder).toBeTruthy();
    });

    const framedButton = (label: string): HTMLButtonElement | undefined =>
      [...(frame.nativeElement as HTMLElement).querySelectorAll<HTMLButtonElement>('.kc-bar-data-button')].find((button) => button.getAttribute('aria-label')?.startsWith(label));

    it('offers the paperclip in the frame’s bar and opens its own file dialog within the same click', async () => {
      const picker = own<HTMLInputElement>('#bar-attach-picker')!;
      let opened = 0;
      picker.click = () => (opened += 1);

      framedButton('Attach a file')!.click();

      expect(opened).toBe(1);
    });

    it('takes the text as written from a button of the frame’s bar', async () => {
      const button = framedButton('Take the text exactly as written')!;
      expect(button.getAttribute('aria-pressed')).toBe('false');

      button.click();
      await round();

      expect(framedButton('Take the text exactly as written')!.getAttribute('aria-pressed')).toBe('true');
      expect(own<HTMLInputElement>('#bar-verbatim')!.checked).toBe(true);
    });

    it('posts the order on Ctrl+Enter in the frame’s field', async () => {
      posting.post.mockReturnValue(of(turn));
      framed().dispatchEvent(beforeInput('insertText', 'an order'));
      framed().value = 'an order';
      framed().dispatchEvent(inputEvent('insertText', 'an order'));
      await round();

      framed().dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', ctrlKey: true, bubbles: true, cancelable: true }));
      await round();

      expect(posting.post).toHaveBeenCalledTimes(1);
      expect(posting.post.mock.calls[0][0].text).toBe('an order');
    });

    it('takes back the speech notice as soon as the person types in the frame’s field', async () => {
      const speech = page.debugElement.query(By.directive(BarComponent)).componentInstance as BarComponent;
      const cleared = vi.spyOn(speech.speech, 'clearMessage');
      framed().dispatchEvent(beforeInput('insertText', 'x'));
      framed().value = 'x';
      framed().dispatchEvent(inputEvent('insertText', 'x'));
      await round();

      expect(cleared).toHaveBeenCalled();
    });

    const framedText = (): string => ((frame.nativeElement as HTMLElement).textContent ?? '').replace(/\s+/g, ' ');
    const typeFramed = async (text: string): Promise<void> => {
      framed().dispatchEvent(beforeInput('insertText', text));
      framed().value += text;
      framed().dispatchEvent(inputEvent('insertText', text));
      await round();
    };
    const sendFramed = async (): Promise<void> => {
      framed().dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true }));
      await round();
    };
    const dropFramed = async (file: File): Promise<Event> => {
      const drop = new Event('drop', { bubbles: true, cancelable: true });
      Object.defineProperty(drop, 'dataTransfer', { value: { types: ['Files'], files: [file], getData: () => '' } });
      framed().dispatchEvent(drop);
      await round();
      return drop;
    };
    const showOrder = async (): Promise<void> => {
      orders.get.mockReturnValue(of(orderOf({ state: 'Open' })));
      TestBed.inject(OrderFocusService).showHere('o1');
      await round();
    };

    it('attaches a file dropped on the frame’s field, as its own drop area does', async () => {
      const drop = await dropFramed(fileOf('brief.docx'));

      expect(drop.defaultPrevented).toBe(true);
      expect(framedButton('1 ')!.getAttribute('aria-label')).toContain('brief.docx');
    });

    it('offers to let go of the order from the frame’s bar', async () => {
      await showOrder();
      const unbind = (): HTMLButtonElement | undefined => framedButton(englishText('bar.unbind', { subject: 'Offerte' }));

      unbind()!.click();
      await round();

      expect(unbind()).toBeUndefined();
      expect(framed().placeholder).not.toContain('Offerte');
    });

    it('asks about inserted values in the frame’s bar and sends with the consent given there', async () => {
      await showOrder();
      posting.revise.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'insertedValuesConfirm' } })));
      await typeFramed('Kürzer bitte');
      await sendFramed();
      expect(framedText()).toContain(englishText('draft.inserted-values-question'));

      framedButton(englishText('draft.inserted-values-confirm'))!.click();
      await round();

      expect(posting.revise).toHaveBeenNthCalledWith(2, 'o1', 'Kürzer bitte', [], true);
    });

    it('takes the next format from the frame’s bar and sends with it', async () => {
      framedButton('Take the text exactly as written')!.click();
      await round();
      const format = (): HTMLButtonElement => framedButton(englishText('window.format'))!;
      const before = format().getAttribute('aria-label');

      format().click();
      await round();
      expect(format().getAttribute('aria-label')).not.toBe(before);
      await typeFramed('# Notiz');
      await sendFramed();

      expect(posting.post).toHaveBeenCalledWith({ text: '# Notiz', verbatim: true, templateKey: 'note', files: [] });
    });

    it('shows the whole reason of a refused order under the row of the frame’s bar', async () => {
      posting.post.mockReturnValue(throwError(() => new Error('refused')));
      await typeFramed('Mach mir eine Offerte');
      await sendFramed();

      const bar = frame.nativeElement as HTMLElement;
      expect(bar.querySelector('.kc-bar-status-below .kc-bar-note-error')?.textContent?.trim()).toBeTruthy();
      expect(bar.querySelector('.kc-bar-row .kc-bar-flag-error')).toBeNull();
    });

    it('says in the frame’s bar where the text goes and why a file was refused', async () => {
      await typeFramed('Text');
      expect(framedText()).toContain('qwen3');

      await dropFramed(fileOf('bild.png'));

      expect(framedText()).toContain('bild.png');
    });

    it('keeps text pasted into the frame’s field foreign in its own field', async () => {
      framed().dispatchEvent(beforeInput('insertText', 'my words '));
      framed().value = 'my words ';
      framed().dispatchEvent(inputEvent('insertText', 'my words '));
      await round();
      framed().dispatchEvent(pasteEvent('from elsewhere'));
      framed().value = 'my words from elsewhere';
      framed().dispatchEvent(inputEvent('insertFromPaste', 'from elsewhere'));
      await round();

      const kept = page.debugElement.query(By.directive(KcBarFieldDirective)).injector.get(KcBarFieldDirective);
      expect(own<HTMLTextAreaElement>('#bar-field')!.value).toBe('my words from elsewhere');
      expect(kept.runs().map((run) => [run.origin, run.text])).toEqual([
        ['Typed', 'my words '],
        ['Foreign', 'from elsewhere'],
      ]);
    });
  });
});
