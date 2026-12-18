// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { readFileSync } from 'fs';
import { dirname, resolve } from 'path';
import { fileURLToPath } from 'url';
import { BAR_ESCAPE_URL, BAR_ORDER_PARAMETER, BAR_TOGGLE_ANSWER_URL } from './bar-signal.constants';
import { PANEL_CLOSE_URL, PANEL_OPEN_URL } from './panel-signal.constants';
import { ORDER_QUERY_PARAMETER, PANEL_URL } from './app-paths.constants';

const SHELL_SOURCES = resolve(dirname(fileURLToPath(import.meta.url)), '../../../../../Klacks.Pennino.Shell/src-tauri/src');

describe('panel signal constants', () => {
  const panelSignal = readFileSync(resolve(SHELL_SOURCES, 'panel_signal.rs'), 'utf8');
  const panelWindow = readFileSync(resolve(SHELL_SOURCES, 'panel_window.rs'), 'utf8');
  const barSignal = readFileSync(resolve(SHELL_SOURCES, 'bar_signal.rs'), 'utf8');

  it('are the same paths the shell classifies for the panel', () => {
    expect(panelSignal).toContain(`PANEL_PATH: &str = "${PANEL_URL}";`);
    expect(panelSignal).toContain(`PANEL_CLOSE_PATH: &str = "${PANEL_CLOSE_URL}";`);
    expect(panelSignal).toContain(`PANEL_OPEN_PATH: &str = "${PANEL_OPEN_URL}";`);
    expect(barSignal).toContain(`BAR_ORDER_PARAMETER: &str = "${BAR_ORDER_PARAMETER}";`);
    expect(panelWindow).toContain(`PANEL_ORDER_PARAMETER: &str = "${ORDER_QUERY_PARAMETER}";`);
  });

  it('are the same bar paths the shell turns into panel actions', () => {
    expect(barSignal).toContain(`BAR_ESCAPE_PATH: &str = "${BAR_ESCAPE_URL}";`);
    expect(barSignal).toContain(`BAR_TOGGLE_ANSWER_PATH: &str = "${BAR_TOGGLE_ANSWER_URL}";`);
  });
});
