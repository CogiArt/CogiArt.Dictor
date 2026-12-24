// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { MCP_PUBLIC_BASE_URL } from '../constants/mcp.constants';
import { mcpBaseUrl } from './mcp-base-url.helper';

describe('mcpBaseUrl', () => {
  it('is the public origin of a page served from a server over https', () => {
    expect(mcpBaseUrl(new URL('https://dictor.example.org/settings'), false)).toBe('https://dictor.example.org');
  });

  it.each([
    ['http://127.0.0.1:5190/settings', 'http://127.0.0.1:5190'],
    ['http://localhost:5190/', 'http://127.0.0.1:5190'],
    ['http://[::1]:5190/', 'http://[::1]:5190'],
  ])('follows the port the page on this computer is served on: %s', (page, expected) => {
    expect(mcpBaseUrl(new URL(page), false)).toBe(expected);
  });

  it('is the shipped address under the development server, whose own port serves no tools', () => {
    expect(mcpBaseUrl(new URL('http://localhost:4200/'), true)).toBe(MCP_PUBLIC_BASE_URL);
  });

  it.each(['http://tauri.localhost/', 'http://192.0.2.7:5090/'])('is the shipped address for a page that is not the API: %s', (page) => {
    expect(mcpBaseUrl(new URL(page), false)).toBe(MCP_PUBLIC_BASE_URL);
  });
});
