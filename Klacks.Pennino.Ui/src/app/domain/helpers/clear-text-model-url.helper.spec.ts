// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { sendsKeyInClearText } from './clear-text-model-url.helper';

describe('sendsKeyInClearText', () => {
  it.each(['http://192.168.1.20:1234/v1', 'http://ollama.lan:11434', 'HTTP://10.0.0.5/v1'])('warns for plain http to %s', (url) => {
    expect(sendsKeyInClearText(url)).toBe(true);
  });

  it.each([
    'https://api.deepseek.com',
    'http://127.0.0.1:11434/v1',
    'http://127.5.0.1:8080',
    'http://localhost:1234/v1',
    'http://[::1]:11434',
    'not a url',
    '',
  ])('does not warn for %s', (url) => {
    expect(sendsKeyInClearText(url)).toBe(false);
  });
});
