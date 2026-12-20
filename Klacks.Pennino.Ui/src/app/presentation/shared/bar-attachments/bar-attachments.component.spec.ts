// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { ComponentFixture, TestBed } from '@angular/core/testing';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { BarAttachmentsComponent } from './bar-attachments.component';

const file = (name: string, size = 100): File => new File([new Uint8Array(size)], name, { lastModified: 1 });

describe('BarAttachmentsComponent', () => {
  let fixture: ComponentFixture<BarAttachmentsComponent>;
  let focusRequests: number;

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const query = <T extends HTMLElement>(selector: string): T | null => element().querySelector<T>(selector);

  const create = (takesAttachments = true): void => {
    fixture = TestBed.createComponent(BarAttachmentsComponent);
    fixture.componentRef.setInput('takesAttachments', takesAttachments);
    focusRequests = 0;
    fixture.componentInstance.focusRequested.subscribe(() => (focusRequests += 1));
    fixture.detectChanges();
  };

  const pick = (...files: File[]): void => {
    const picker = query<HTMLInputElement>('#bar-attach-picker');
    if (picker === null) throw new Error('no picker');
    Object.defineProperty(picker, 'files', { value: files, configurable: true });
    picker.dispatchEvent(new Event('change'));
    fixture.detectChanges();
  };

  const dropEvent = (types: string[], files: File[] = []): DragEvent => {
    const event = new Event('drop', { bubbles: true, cancelable: true }) as DragEvent;
    Object.defineProperty(event, 'dataTransfer', { value: { types, files } });
    return event;
  };

  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [BarAttachmentsComponent], providers: [englishTranslation()] });
    useEnglish();
  });

  afterEach(() => TestBed.resetTestingModule());

  it('offers the paperclip while attachments are taken and keeps it off while the order is taken as written', () => {
    create();
    expect(query<HTMLButtonElement>('#bar-attach')?.disabled).toBe(false);
    expect(query('#bar-attach')?.getAttribute('title')).toContain('Attach a file');

    fixture.componentRef.setInput('takesAttachments', false);
    fixture.detectChanges();
    expect(query<HTMLButtonElement>('#bar-attach')?.disabled).toBe(true);

    fixture.componentRef.setInput('takesAttachments', true);
    fixture.componentRef.setInput('busy', true);
    fixture.detectChanges();
    expect(query<HTMLButtonElement>('#bar-attach')?.disabled).toBe(true);
  });

  it('shows the number of files on the paperclip with their names in the tooltip and removes them all with one command', () => {
    create();

    pick(file('a.pdf'), file('b.docx'));

    expect(query('#bar-attach-count')?.textContent?.trim()).toBe('2');
    expect(query('#bar-attach')?.getAttribute('title')).toContain('a.pdf');
    expect(focusRequests).toBe(1);
    query('#bar-attach-clear')?.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.files()).toEqual([]);
    expect(query('#bar-attach-count')).toBeNull();
    expect(query('#bar-attach-clear')).toBeNull();
    expect(focusRequests).toBe(2);
  });

  it('refuses a wrong type, a file over 10 MB and a sixth file inline with the file name', () => {
    create();

    pick(file('programm.exe'));
    expect(query('#bar-attach-error')?.textContent).toContain('Pennino cannot read this file type');
    expect(query('#bar-attach-error')?.getAttribute('title')).toContain('programm.exe');

    pick(file('gross.pdf', 10 * 1024 * 1024 + 1));
    expect(query('#bar-attach-error')?.textContent).toContain('larger than 10 MB');

    pick(file('1.txt'), file('2.txt'), file('3.txt'), file('4.txt'), file('5.txt'), file('6.txt'));
    expect(query('#bar-attach-error')?.textContent).toContain('At most 5 files');
    expect(fixture.componentInstance.files().length).toBe(5);
  });

  it('takes dropped files and keeps the drop from opening the file', () => {
    create();
    const event = dropEvent(['Files'], [file('alt.pdf')]);

    fixture.componentInstance.onDrop(event);
    fixture.detectChanges();

    expect(event.defaultPrevented).toBe(true);
    expect(fixture.componentInstance.files().map((kept) => kept.name)).toEqual(['alt.pdf']);
  });

  it('leaves a drop that carries text alone, so the field takes it as foreign text', () => {
    create();
    const event = dropEvent(['Files', 'text/plain'], [file('alt.pdf')]);

    fixture.componentInstance.onDrop(event);
    fixture.componentInstance.onDragOver(event);

    expect(event.defaultPrevented).toBe(false);
    expect(fixture.componentInstance.files()).toEqual([]);
  });

  it('takes no dropped files for an order taken as written and says why', () => {
    create(false);
    const event = dropEvent(['Files'], [file('alt.pdf')]);

    fixture.componentInstance.onDrop(event);
    fixture.detectChanges();

    expect(event.defaultPrevented).toBe(true);
    expect(fixture.componentInstance.files()).toEqual([]);
    expect(query('#bar-attach-error')?.textContent).toContain('Attachments need a model');
  });

  it('clears the inline refusal on request', () => {
    create();
    pick(file('programm.exe'));

    fixture.componentInstance.clearError();
    fixture.detectChanges();

    expect(query('#bar-attach-error')).toBeNull();
  });
});
