// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { ComponentFixture, TestBed } from '@angular/core/testing';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { PlaceholderFillComponent } from './placeholder-fill.component';

describe('PlaceholderFillComponent', () => {
  let fixture: ComponentFixture<PlaceholderFillComponent>;
  let emitted: Record<string, string>[];

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const query = (selector: string): HTMLElement | null => element().querySelector(selector);
  const type = (index: number, value: string): void => {
    const input = query(`#placeholder-value-${index}`) as HTMLInputElement;
    input.value = value;
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  };

  const create = async (placeholders: readonly string[], editable = true): Promise<void> => {
    fixture = TestBed.createComponent(PlaceholderFillComponent);
    fixture.componentRef.setInput('orderId', 'o1');
    fixture.componentRef.setInput('placeholders', placeholders);
    fixture.componentRef.setInput('editable', editable);
    emitted = [];
    fixture.componentInstance.fill.subscribe((values) => emitted.push(values));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [PlaceholderFillComponent], providers: [englishTranslation()] });
    useEnglish();
  });

  afterEach(() => TestBed.resetTestingModule());

  it('keeps the insert button disabled until a value is typed', async () => {
    await create(['NAME-0001']);

    expect((query('#placeholder-fill-insert') as HTMLButtonElement).disabled).toBe(true);
    type(0, '   ');
    expect((query('#placeholder-fill-insert') as HTMLButtonElement).disabled).toBe(true);
    type(0, 'Anna');
    expect((query('#placeholder-fill-insert') as HTMLButtonElement).disabled).toBe(false);
  });

  it('emits the trimmed values and leaves empty ones out', async () => {
    await create(['NAME-0001', 'NAME-0001-1', 'MAIL-0001']);

    type(0, '  Anna Muster  ');
    type(2, 'anna@example.ch');
    query('#placeholder-fill-insert')?.click();

    expect(emitted).toEqual([{ 'NAME-0001': 'Anna Muster', 'MAIL-0001': 'anna@example.ch' }]);
  });

  it('keeps the value of a placeholder that is still listed and forgets the one that is gone', async () => {
    await create(['NAME-0001', 'MAIL-0001']);
    type(0, 'Anna');
    type(1, 'anna@example.ch');

    fixture.componentRef.setInput('placeholders', ['MAIL-0001']);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.componentInstance.values()).toEqual({ 'MAIL-0001': 'anna@example.ch' });
    expect((query('#placeholder-value-0') as HTMLInputElement).value).toBe('anna@example.ch');
  });

  it('forgets every typed value for another order with the same placeholders', async () => {
    await create(['NAME-0001']);
    type(0, 'Anna');

    fixture.componentRef.setInput('orderId', 'o2');
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.componentInstance.values()).toEqual({});
    expect((query('#placeholder-value-0') as HTMLInputElement).value).toBe('');
  });

  it('limits a value to one line of the allowed length', async () => {
    await create(['NAME-0001']);

    const input = query('#placeholder-value-0') as HTMLInputElement;
    expect(input.type).toBe('text');
    expect(input.maxLength).toBe(200);
    expect(input.getAttribute('spellcheck')).toBe('false');
  });

  it('shows only the warning when the draft cannot change any more', async () => {
    await create(['NAME-0001'], false);

    expect(query('#draft-placeholder-warning')?.textContent).toContain('Open placeholders');
    expect(query('#placeholder-fill')).toBeNull();
  });
});
