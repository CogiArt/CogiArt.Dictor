// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { McpKeysService } from '../../../application/mcp/mcp-keys.service';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { McpKeyDialogComponent } from './mcp-key-dialog.component';

const PLAIN_KEY = 'pennino_mcp_AbCdEfGhIjKlMnOpQrStUvWxYz0123456789-_abcd';
const CREATED = { id: 'k1', label: 'Claude Code', displaySuffix: 'abcd', visibility: 'AllOrders', createdUtc: '', expiresUtc: '', plainKey: PLAIN_KEY };

describe('McpKeyDialogComponent', () => {
  let fixture: ComponentFixture<McpKeyDialogComponent>;
  const keys = { create: vi.fn() };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const query = (selector: string): HTMLElement | null => element().querySelector(selector);
  const text = (selector: string): string => query(selector)?.textContent?.replace(/\s+/g, ' ').trim() ?? '';
  const click = (selector: string): void => {
    (query(selector) as HTMLElement).click();
    fixture.detectChanges();
  };
  const type = (value: string): void => {
    const input = query('#mcp-key-label') as HTMLInputElement;
    input.value = value;
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  };

  beforeEach(() => {
    vi.clearAllMocks();
    TestBed.configureTestingModule({
      imports: [McpKeyDialogComponent],
      providers: [englishTranslation(), { provide: McpKeysService, useValue: keys }],
    });
    useEnglish();
    fixture = TestBed.createComponent(McpKeyDialogComponent);
    fixture.detectChanges();
  });

  afterEach(() => TestBed.resetTestingModule());

  it('creates nothing without a name and limits the name to 60 characters', () => {
    expect((query('#mcp-key-create') as HTMLButtonElement).disabled).toBe(true);
    expect(query('#mcp-key-label')?.getAttribute('maxlength')).toBe('60');
    type('   ');
    expect((query('#mcp-key-create') as HTMLButtonElement).disabled).toBe(true);
    type('Claude Code');
    expect((query('#mcp-key-create') as HTMLButtonElement).disabled).toBe(false);
  });

  it('sees only its own orders by default and warns before all orders', () => {
    expect((query('#mcp-key-visibility-own') as HTMLInputElement).checked).toBe(true);
    expect(query('#mcp-key-all-warning')).toBeNull();

    click('#mcp-key-visibility-all');

    expect(text('#mcp-key-all-warning')).toContain("goes to the tool's provider");
  });

  it('sends the trimmed name and the visibility, shows the key once with the warning and tells the card without the key', () => {
    keys.create.mockReturnValue(of(CREATED));
    const created = vi.fn();
    fixture.componentInstance.keyCreated.subscribe(created);
    type('  Claude Code ');
    click('#mcp-key-visibility-all');
    click('#mcp-key-create');

    expect(keys.create).toHaveBeenCalledWith({ label: 'Claude Code', visibility: 'AllOrders' });
    expect(text('#mcp-key-value')).toBe(PLAIN_KEY);
    expect(text('#mcp-key-once')).toContain('shown only now and never again');
    expect(text('#mcp-key-once')).toContain('clipboard history');
    expect(created).toHaveBeenCalledWith(undefined);
  });

  it('copies the key only on the copy command', async () => {
    const writeText = vi.fn().mockResolvedValue(undefined);
    Object.defineProperty(navigator, 'clipboard', { value: { writeText }, configurable: true });
    keys.create.mockReturnValue(of(CREATED));
    type('Claude Code');
    click('#mcp-key-create');
    expect(writeText).not.toHaveBeenCalled();

    click('#mcp-key-copy');
    await fixture.whenStable();
    fixture.detectChanges();

    expect(writeText).toHaveBeenCalledWith(PLAIN_KEY);
    expect(text('#mcp-key-copy-status')).toBe('The key is copied.');
  });

  it('drops the key when it closes and tells the card without a value', () => {
    keys.create.mockReturnValue(of(CREATED));
    const closed = vi.fn();
    fixture.componentInstance.closed.subscribe(closed);
    type('Claude Code');
    click('#mcp-key-create');

    click('#mcp-key-close');

    expect(fixture.componentInstance.plainKey()).toBeNull();
    expect(closed).toHaveBeenCalledWith(undefined);
  });

  it('drops the key when it is destroyed', () => {
    keys.create.mockReturnValue(of(CREATED));
    type('Claude Code');
    click('#mcp-key-create');
    const dialog = fixture.componentInstance;

    fixture.destroy();

    expect(dialog.plainKey()).toBeNull();
  });

  it.each([
    [400, 'labelInvalid', 'The name must be 1 to 60 characters long'],
    [409, 'tooManyTokens', '10 keys are already active. Revoke one first.'],
  ])('says the refusal %s %s in words and keeps the form', (status, code, expected) => {
    keys.create.mockReturnValue(throwError(() => new HttpErrorResponse({ status, error: { code } })));
    type('Claude Code');
    click('#mcp-key-create');

    expect(text('#mcp-key-error')).toContain(expected);
    expect(query('#mcp-key-form')).not.toBeNull();
    expect(query('#mcp-key-value')).toBeNull();
  });
});
