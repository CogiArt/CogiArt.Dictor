// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AudioCaptureService } from '@klacks/common/speech/media/audio-capture.service';
import { DocumentTemplate } from '../../../domain/models/orders/document-template.interface';
import { OrderInput } from '../../../domain/models/orders/order-input.interface';
import { fakeAudioCapture } from '../../../testing/fake-audio-capture.testing';
import { FakeSpeechApi, UNREADY_SPEECH } from '../../../testing/fake-speech-api.testing';
import { speechTesting } from '../../../testing/speech.testing';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { OrderInputComponent } from './order-input.component';

const templateOf = (key: string, verbatimAllowed: boolean): DocumentTemplate => ({
  key,
  format: key === 'markdown' ? 'Markdown' : 'Docx',
  nameKey: `templates.${key}.name`,
  descriptionKey: `templates.${key}.description`,
  verbatimAllowed,
});

const TEMPLATES = [templateOf('letter', true), templateOf('offer', false), templateOf('note', true), templateOf('markdown', true)];

const TALK_KEY = ' ';
const HELD_LONG_ENOUGH_MS = 350;

describe('OrderInputComponent', () => {
  let fixture: ComponentFixture<OrderInputComponent>;
  let sent: OrderInput[];
  let speechApi: FakeSpeechApi;
  let capture: ReturnType<typeof fakeAudioCapture>;

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const query = <T extends HTMLElement>(selector: string): T | null => element().querySelector<T>(selector);

  const create = async (modelConfigured: boolean, layout: 'full' | 'bar' = 'full'): Promise<void> => {
    fixture = TestBed.createComponent(OrderInputComponent);
    fixture.componentRef.setInput('layout', layout);
    fixture.componentRef.setInput('templates', TEMPLATES);
    fixture.componentRef.setInput('modelConfigured', modelConfigured);
    sent = [];
    fixture.componentInstance.submitted.subscribe((order) => sent.push(order));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  const type = (text: string): void => {
    fixture.componentInstance.text.set(text);
    fixture.detectChanges();
  };

  const settle = async (): Promise<void> => {
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();
  };

  const answer = async (text: string, correction: 'corrected' | 'uncorrected-timeout'): Promise<void> => {
    const request = speechApi.transcriptions.at(-1);
    request?.answer.next({ text, correction });
    request?.answer.complete();
    await settle();
  };

  const dictate = async (text: string, correction: 'corrected' | 'uncorrected-timeout'): Promise<void> => {
    query<HTMLButtonElement>('#order-input-mic')?.click();
    await settle();
    query<HTMLButtonElement>('#order-input-mic')?.click();
    await settle();
    await answer(text, correction);
  };

  beforeEach(() => {
    localStorage.clear();
    capture = fakeAudioCapture();
    speechApi = new FakeSpeechApi();
    TestBed.configureTestingModule({
      imports: [OrderInputComponent],
      providers: [englishTranslation(), ...speechTesting(speechApi), { provide: AudioCaptureService, useValue: capture }],
    });
    useEnglish();
  });

  afterEach(() => TestBed.resetTestingModule());

  it('sends a model order without a template and hides the format while the switch is off', async () => {
    await create(true);
    expect(query('#order-input-format')).toBeNull();

    type('Offer to Muster AG');
    query('#order-input-send')?.click();

    expect(sent).toEqual([{ text: 'Offer to Muster AG', verbatim: false, templateKey: null, files: [] }]);
  });

  it('offers only the formats that allow verbatim text once the switch is on', async () => {
    await create(true);
    query<HTMLInputElement>('#order-input-verbatim')?.click();
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const options = [...(query<HTMLSelectElement>('#order-input-format')?.options ?? [])].map((option) => option.value);
    expect(options).toEqual(['letter', 'note', 'markdown']);

    fixture.componentInstance.templateKey.set('markdown');
    type('# Ticket');
    query('#order-input-send')?.click();
    expect(sent).toEqual([{ text: '# Ticket', verbatim: true, templateKey: 'markdown', files: [] }]);
  });

  it('takes every text as written when no model is set up, with the switch on and locked', async () => {
    await create(false);

    expect(query<HTMLInputElement>('#order-input-verbatim')?.disabled).toBe(true);
    expect(query('#order-input-format')).not.toBeNull();
    type('Hallo');
    query('#order-input-send')?.click();
    expect(sent).toEqual([{ text: 'Hallo', verbatim: true, templateKey: 'letter', files: [] }]);
  });

  it('sends nothing for an empty text and sends on Ctrl+Enter', async () => {
    await create(true);
    query('#order-input-send')?.click();
    expect(sent).toEqual([]);

    type('Note: call back');
    query('#order-input-text')?.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', ctrlKey: true }));
    expect(sent).toHaveLength(1);
  });

  it('offers the microphone while the recognition is ready and the paperclip for a model order', async () => {
    await create(true);

    expect(query<HTMLButtonElement>('#order-input-mic')?.disabled).toBe(false);
    expect(query('#order-input-mic')?.getAttribute('title')).toContain('Dictate');
    expect(query<HTMLButtonElement>('#order-input-attach')?.disabled).toBe(false);
  });

  it('keeps the microphone off and says where to set it up while the recognition is not ready', async () => {
    speechApi.statusValue = UNREADY_SPEECH;
    await create(true);

    expect(query<HTMLButtonElement>('#order-input-mic')?.disabled).toBe(true);
    expect(query('#order-input-mic')?.getAttribute('title')).toContain('settings');
  });

  describe('dictation', () => {
    it('records on a click, recognises on the second and puts the text into the field without sending it', async () => {
      await create(true);
      type('Offer to Muster AG:');

      await dictate('three days of workshop', 'corrected');

      expect(speechApi.transcriptions.map((request) => [request.language, request.correct])).toEqual([['en', true]]);
      expect(fixture.componentInstance.text()).toBe('Offer to Muster AG: three days of workshop');
      expect(query<HTMLTextAreaElement>('#order-input-text')?.disabled).toBe(false);
      expect(sent).toEqual([]);
      expect(query('#order-input-uncorrected')).toBeNull();
    });

    it('marks a text that came back without its correction as uncorrected', async () => {
      await create(true, 'bar');

      await dictate('offerte an muster ag', 'uncorrected-timeout');

      expect(fixture.componentInstance.text()).toBe('offerte an muster ag');
      expect(query('#order-input-line')?.classList).toContain('order-input-uncorrected');
      expect(query('#order-input-uncorrected')?.textContent).toContain('uncorrected');
    });

    it('drops a recording on cancel and sends nothing to the recognition', async () => {
      await create(true, 'bar');
      query<HTMLButtonElement>('#order-input-mic')?.click();
      await settle();

      expect(fixture.componentInstance.cancelSpeech()).toBe(true);
      expect(fixture.componentInstance.cancelSpeech()).toBe(false);
      expect(speechApi.transcriptions).toEqual([]);
    });

    it('drops the uncorrected mark once the text was sent or the field emptied', async () => {
      await create(true, 'bar');
      await dictate('offerte an muster ag', 'uncorrected-timeout');

      query<HTMLButtonElement>('#order-input-send')?.click();
      fixture.detectChanges();
      expect(sent.map((order) => order.text)).toEqual(['offerte an muster ag']);
      expect(query('#order-input-uncorrected')).toBeNull();

      type('');
      type('typed by hand');
      expect(query('#order-input-uncorrected')).toBeNull();
    });

    it('does not talk on the space bar while the talk mode is off', async () => {
      await create(true, 'bar');

      expect(fixture.componentInstance.holdToTalk()).toBe(false);
      query('#order-input-line')?.dispatchEvent(new KeyboardEvent('keydown', { key: TALK_KEY, bubbles: true }));
      await settle();
      expect(capture.start).not.toHaveBeenCalled();
    });

    it('talks while the space bar is held in the empty bar field when the talk mode is on', async () => {
      localStorage.setItem('pennino.talk-mode', 'on');
      await create(true, 'bar');
      expect(fixture.componentInstance.holdToTalk()).toBe(true);

      query('#order-input-line')?.dispatchEvent(new KeyboardEvent('keydown', { key: TALK_KEY, bubbles: true }));
      await settle();
      expect(fixture.componentInstance.recording()).toBe(true);
      await new Promise((resolve) => setTimeout(resolve, HELD_LONG_ENOUGH_MS));
      document.dispatchEvent(new KeyboardEvent('keyup', { key: TALK_KEY }));
      await settle();
      await answer('Brief an die Gemeinde', 'corrected');

      expect(speechApi.transcriptions).toHaveLength(1);
      expect(fixture.componentInstance.text()).toBe('Brief an die Gemeinde');
      expect(sent).toEqual([]);
    });
  });

  it('hides the switch and sends the plain text of a revision', async () => {
    await create(true);
    fixture.componentRef.setInput('revising', true);
    fixture.detectChanges();

    expect(query('#order-input-verbatim')).toBeNull();
    type('Make it shorter');
    query('#order-input-send')?.click();
    expect(sent).toEqual([{ text: 'Make it shorter', verbatim: false, templateKey: null, files: [] }]);
  });

  it('in the bar layout shows one line without switch and format, and sends on Enter', async () => {
    await create(true, 'bar');

    expect(query('#order-input-text')).toBeNull();
    expect(query('#order-input-verbatim')).toBeNull();
    expect(query('#order-input-format')).toBeNull();
    expect(query<HTMLButtonElement>('#order-input-mic')?.disabled).toBe(false);
    expect(query<HTMLButtonElement>('#order-input-attach')?.disabled).toBe(false);

    type('Offer to Muster AG');
    query('#order-input-line')?.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
    expect(sent).toEqual([{ text: 'Offer to Muster AG', verbatim: false, templateKey: null, files: [] }]);
  });

  it('in the bar layout without a model takes the text as written in the first verbatim format', async () => {
    await create(false, 'bar');

    type('Hallo');
    query('#order-input-send')?.click();
    expect(sent).toEqual([{ text: 'Hallo', verbatim: true, templateKey: 'letter', files: [] }]);
  });

  describe('attachments', () => {
    const file = (name: string, size = 100): File => new File([new Uint8Array(size)], name, { lastModified: 1 });

    const pick = (...files: File[]): void => {
      const picker = query<HTMLInputElement>('#order-input-picker');
      if (picker === null) throw new Error('no picker');
      Object.defineProperty(picker, 'files', { value: files, configurable: true });
      picker.dispatchEvent(new Event('change'));
      fixture.detectChanges();
    };

    const drop = (...files: File[]): DragEvent => {
      const event = new Event('drop', { bubbles: true, cancelable: true }) as DragEvent;
      Object.defineProperty(event, 'dataTransfer', { value: { types: ['Files'], files } });
      element().dispatchEvent(event);
      fixture.detectChanges();
      return event;
    };

    it('lists picked files as chips with name and size and sends them with the order', async () => {
      await create(true);
      const offer = file('offerte.docx', 2048);

      pick(offer, file('notiz.md'));

      const chips = [...element().querySelectorAll('.order-input-chip')].map((chip) => chip.textContent?.replace(/\s+/g, '').trim());
      expect(chips).toEqual(['offerte.docx2KB', 'notiz.md100B']);
      type('Offer like this one');
      query('#order-input-send')?.click();
      expect(sent[0].files.map((sentFile) => sentFile.name)).toEqual(['offerte.docx', 'notiz.md']);
    });

    it('removes one chip with its command', async () => {
      await create(true);
      pick(file('a.txt'), file('b.txt'));

      element().querySelector<HTMLButtonElement>('.order-input-chip-remove')?.click();
      fixture.detectChanges();

      expect(fixture.componentInstance.files().map((kept) => kept.name)).toEqual(['b.txt']);
    });

    it('refuses a wrong type, a file over 10 MB and a sixth file inline with the file name', async () => {
      await create(true);

      pick(file('programm.exe'));
      expect(query('#order-input-attach-error')?.textContent).toContain('Pennino cannot read this file type');
      expect(query('#order-input-attach-error')?.textContent).toContain('programm.exe');

      pick(file('gross.pdf', 10 * 1024 * 1024 + 1));
      expect(query('#order-input-attach-error')?.textContent).toContain('larger than 10 MB');

      pick(file('1.txt'), file('2.txt'), file('3.txt'), file('4.txt'), file('5.txt'), file('6.txt'));
      expect(query('#order-input-attach-error')?.textContent).toContain('At most 5 files');
      expect(fixture.componentInstance.files().length).toBe(5);
    });

    it('takes dropped files and keeps the drop from opening the file', async () => {
      await create(true);

      const event = drop(file('alt.pdf'));

      expect(event.defaultPrevented).toBe(true);
      expect(fixture.componentInstance.files().map((kept) => kept.name)).toEqual(['alt.pdf']);
    });

    it('takes no attachments for a verbatim order and says why', async () => {
      await create(false);

      expect(query<HTMLButtonElement>('#order-input-attach')?.disabled).toBe(true);
      const event = drop(file('alt.pdf'));
      expect(event.defaultPrevented).toBe(true);
      expect(fixture.componentInstance.files()).toEqual([]);
      expect(query('#order-input-attach-error')?.textContent).toContain('Attachments need a model');
    });

    it('removes attached files and says why when the owner turns on taking the text as written', async () => {
      await create(true);
      pick(file('alt.pdf'));

      query<HTMLInputElement>('#order-input-verbatim')?.click();
      fixture.detectChanges();

      expect(fixture.componentInstance.files()).toEqual([]);
      expect(query('#order-input-attach-error')?.textContent).toContain('Attachments need a model');
    });

    it('in the bar shows the number of files on the paperclip and removes them all with one command', async () => {
      await create(true, 'bar');
      pick(file('a.pdf'), file('b.docx'));

      expect(query('#order-input-count')?.textContent?.trim()).toBe('2');
      expect(query('#order-input-attach')?.getAttribute('title')).toContain('a.pdf');
      query('#order-input-detach-all')?.click();
      fixture.detectChanges();

      expect(fixture.componentInstance.files()).toEqual([]);
      expect(query('#order-input-count')).toBeNull();
    });
  });
});
