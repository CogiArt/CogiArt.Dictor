// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { McpKeysService } from '../../../application/mcp/mcp-keys.service';
import { MCP_ENDPOINT_URL } from '../../../domain/constants/mcp.constants';
import { McpKeySummary } from '../../../domain/models/mcp/mcp-key-summary.interface';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { ToastService } from '../../toast/toast.service';
import { McpSettingsComponent } from './mcp-settings.component';

const PLAIN_KEY = 'pennino_mcp_AbCdEfGhIjKlMnOpQrStUvWxYz0123456789-_abcd';

const keyOf = (changes: Partial<McpKeySummary> = {}): McpKeySummary => ({
  id: 'k1',
  label: 'Claude Code',
  displaySuffix: 'abcd',
  visibility: 'OwnOrders',
  state: 'Active',
  createdUtc: '2026-12-17T08:00:00Z',
  lastUsedUtc: null,
  expiresUtc: '2027-03-17T08:00:00Z',
  revokedUtc: null,
  ...changes,
});

describe('McpSettingsComponent', () => {
  let fixture: ComponentFixture<McpSettingsComponent>;
  const keys = { list: vi.fn(), create: vi.fn(), revoke: vi.fn() };
  const toast = { showSuccess: vi.fn() };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const query = (selector: string): HTMLElement | null => element().querySelector(selector);
  const text = (selector: string): string => query(selector)?.textContent?.replace(/\s+/g, ' ').trim() ?? '';
  const click = (selector: string): void => {
    (query(selector) as HTMLButtonElement).click();
    fixture.detectChanges();
  };

  const create = (): void => {
    fixture = TestBed.createComponent(McpSettingsComponent);
    fixture.detectChanges();
  };

  beforeEach(() => {
    vi.clearAllMocks();
    keys.list.mockReturnValue(of([]));
    TestBed.configureTestingModule({
      imports: [McpSettingsComponent],
      providers: [englishTranslation(), { provide: McpKeysService, useValue: keys }, { provide: ToastService, useValue: toast }],
    });
    useEnglish();
  });

  afterEach(() => TestBed.resetTestingModule());

  it('explains what a tool can and can never do, where the texts go and that no key means off', () => {
    create();

    expect(text('#mcp-title')).toBe('External AI tools (MCP)');
    expect(text('#mcp-can')).toContain('create, read and revise drafts');
    expect(text('#mcp-never')).toContain('never release, file, discard or send anything, change settings or download files or previews');
    expect(text('#mcp-provider')).toContain('configured AI provider like an order of your own');
    expect(text('#mcp-provider')).toContain('(for Claude: Anthropic)');
    expect(text('#mcp-off')).toBe('Without a key the access is off. A key is valid for 90 days and can be revoked at any time.');
    expect(text('#mcp-keys-empty')).toContain('the access for tools is off');
  });

  it('lists the keys with name, the end of the key, visibility, times and state, and "never" for an unused key', () => {
    keys.list.mockReturnValue(
      of([
        keyOf(),
        keyOf({ id: 'k2', label: 'Desktop', displaySuffix: 'wxyz', visibility: 'AllOrders', state: 'Revoked', lastUsedUtc: '2026-12-17T09:30:00Z' }),
      ]),
    );
    create();

    const rows = [...element().querySelectorAll('#mcp-keys tbody tr')];
    expect(rows).toHaveLength(2);
    const cell = (row: Element, name: string): string => row.querySelector(`.mcp-key-${name}`)?.textContent?.trim() ?? '';
    expect(cell(rows[0], 'label')).toBe('Claude Code');
    expect(cell(rows[0], 'suffix')).toBe('…abcd');
    expect(cell(rows[0], 'visibility')).toBe('Own orders only');
    expect(cell(rows[0], 'last-used')).toBe('never');
    expect(cell(rows[0], 'created')).toMatch(/^2026-12-17 \d\d:\d\d$/);
    expect(cell(rows[0], 'expires')).toMatch(/^2027-03-1[67] \d\d:\d\d$/);
    expect(cell(rows[0], 'state')).toBe('Active');
    expect(cell(rows[1], 'visibility')).toBe('All orders');
    expect(cell(rows[1], 'last-used')).toMatch(/^2026-12-1[78] \d\d:\d\d$/);
    expect(cell(rows[1], 'state')).toBe('Revoked');
    expect(rows[0].querySelector('.mcp-key-revoke')).not.toBeNull();
    expect(rows[1].querySelector('.mcp-key-revoke')).toBeNull();
  });

  it('revokes a key only after the in-page question, then reloads the list', () => {
    keys.list.mockReturnValue(of([keyOf()]));
    keys.revoke.mockReturnValue(of(undefined));
    const confirm = vi.spyOn(window, 'confirm');
    create();

    click('.mcp-key-revoke');
    expect(keys.revoke).not.toHaveBeenCalled();
    expect(text('#mcp-revoke-question')).toContain('Revoke the key "Claude Code"?');

    keys.list.mockReturnValue(of([keyOf({ state: 'Revoked', revokedUtc: '2026-12-17T10:00:00Z' })]));
    click('#mcp-revoke-confirm');

    expect(keys.revoke).toHaveBeenCalledWith('k1');
    expect(toast.showSuccess).toHaveBeenCalledWith('The key is revoked.');
    expect(keys.list).toHaveBeenCalledTimes(2);
    expect(query('#mcp-revoke-question')).toBeNull();
    expect(text('.mcp-key-state')).toBe('Revoked');
    expect(confirm).not.toHaveBeenCalled();
  });

  it('keeps the key when the question is cancelled', () => {
    keys.list.mockReturnValue(of([keyOf()]));
    create();

    click('.mcp-key-revoke');
    click('#mcp-revoke-cancel');

    expect(keys.revoke).not.toHaveBeenCalled();
    expect(query('#mcp-revoke-question')).toBeNull();
  });

  it('says a refused revoke in words and reloads the list', () => {
    keys.list.mockReturnValue(of([keyOf()]));
    keys.revoke.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 404, error: { code: 'notFound' } })));
    create();

    click('.mcp-key-revoke');
    click('#mcp-revoke-confirm');

    expect(text('#mcp-error')).not.toBe('');
    expect(keys.list).toHaveBeenCalledTimes(2);
  });

  it('opens the dialog, shows the created key once, reloads the list and drops the key on close', () => {
    keys.create.mockReturnValue(
      of({ id: 'k1', label: 'Claude Code', displaySuffix: 'abcd', visibility: 'OwnOrders', createdUtc: '', expiresUtc: '', plainKey: PLAIN_KEY }),
    );
    create();

    click('#mcp-key-new');
    const label = query('#mcp-key-label') as HTMLInputElement;
    label.value = 'Claude Code';
    label.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    click('#mcp-key-create');

    expect(keys.create).toHaveBeenCalledWith({ label: 'Claude Code', visibility: 'OwnOrders' });
    expect(text('#mcp-key-value')).toBe(PLAIN_KEY);
    expect(keys.list).toHaveBeenCalledTimes(2);
    expect(query('#mcp-keys')?.textContent ?? '').not.toContain(PLAIN_KEY);

    click('#mcp-key-close');

    expect(query('#mcp-key-dialog')).toBeNull();
    expect(element().textContent).not.toContain(PLAIN_KEY);
  });

  it('shows the connection snippets with the address and a variable, never a key', () => {
    keys.list.mockReturnValue(of([keyOf()]));
    create();

    const code = text('#mcp-connect-code-command');
    const desktop = query('#mcp-connect-desktop-config')?.textContent ?? '';
    expect(text('#mcp-connect-address')).toBe(MCP_ENDPOINT_URL);
    expect(code).toBe(`claude mcp add --transport http pennino ${MCP_ENDPOINT_URL} --header 'Authorization: Bearer \${PENNINO_MCP_KEY}'`);
    expect(desktop).toContain(`"args": ["mcp-remote", "${MCP_ENDPOINT_URL}", "--header", "Authorization:\${PENNINO_MCP}"],`);
    expect(desktop).toContain('"env": { "PENNINO_MCP": "Bearer <your key>" }');
    expect(`${code}${desktop}`).not.toMatch(/pennino_mcp_[A-Za-z0-9_-]{4,}/);
    expect(MCP_ENDPOINT_URL).toBe('http://127.0.0.1:5090/mcp');
    expect(text('#mcp-connect-code-scope')).toContain('Never use --scope project');
    expect(text('#mcp-connect-desktop-plain-text')).toContain('plain text');
    expect(text('#mcp-connect-desktop-allow-http')).toContain('--allow-http');
    expect(text('#mcp-connect-local-only')).toContain('ChatGPT and claude.ai cannot connect');
    expect(text('#mcp-connect-loopback')).toContain('Use 127.0.0.1, not localhost');
    expect(text('#mcp-connect-port')).toContain('port 5090');
    expect(text('#mcp-connect-unchecked')).toContain('not yet been checked with a real tool');
  });

  it('shows no raw key of its texts', () => {
    keys.list.mockReturnValue(of([keyOf()]));
    create();
    click('#mcp-key-new');

    expect(element().textContent).not.toMatch(/\b(?:settings\.mcp|errors|orders)\.[a-z-]+/);
  });
});
