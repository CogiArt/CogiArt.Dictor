// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { readFileSync } from 'fs';
import { dirname, resolve } from 'path';
import { fileURLToPath } from 'url';
import { SHELL_MARKER, SHELL_MIC_PRIVACY_URL, SHELL_MIC_RESET_URL } from './shell-signal.constants';

const SHELL_SOURCE = resolve(
  dirname(fileURLToPath(import.meta.url)),
  '../../../../../CogiArt.Dictor.Shell/src-tauri/src/shell_signal.rs',
);

describe('shell signal constants', () => {
  const rust = readFileSync(SHELL_SOURCE, 'utf8');

  it('are the same paths the shell classifies', () => {
    expect(rust).toContain(`SHELL_MIC_RESET_PATH: &str = "${SHELL_MIC_RESET_URL}";`);
    expect(rust).toContain(`SHELL_MIC_PRIVACY_PATH: &str = "${SHELL_MIC_PRIVACY_URL}";`);
  });

  it('name the marker global the shell defines', () => {
    expect(rust).toContain(`'${SHELL_MARKER}'`);
  });
});
