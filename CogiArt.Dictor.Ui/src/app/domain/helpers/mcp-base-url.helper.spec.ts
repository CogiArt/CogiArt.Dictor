// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { MCP_PUBLIC_BASE_URL } from '../constants/mcp.constants';
import { mcpBaseUrl } from './mcp-base-url.helper';

describe('mcpBaseUrl', () => {
  it('is the public origin of a page served from a server over https', () => {
    expect(mcpBaseUrl(new URL('https://dictor.example.org/settings'))).toBe('https://dictor.example.org');
  });

  it.each(['http://127.0.0.1:5090/', 'http://localhost:4200/', 'https://localhost:5090/', 'http://tauri.localhost/'])(
    'stays the address on this computer for %s', (page) => {
      expect(mcpBaseUrl(new URL(page))).toBe(MCP_PUBLIC_BASE_URL);
    });
});
