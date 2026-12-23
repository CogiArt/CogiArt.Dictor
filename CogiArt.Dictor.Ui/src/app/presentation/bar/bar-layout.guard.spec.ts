// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { readFileSync } from 'fs';
import { dirname, resolve } from 'path';
import { fileURLToPath } from 'url';

const HERE = dirname(fileURLToPath(import.meta.url));
const BAR_STYLES = resolve(HERE, 'bar.component.scss');
const GLOBAL_STYLES = resolve(HERE, '../../../styles.scss');

describe('the bar keeps its field usable and nothing cut off', () => {
  const bar = readFileSync(BAR_STYLES, 'utf8');
  const global = readFileSync(GLOBAL_STYLES, 'utf8');
  const narrow = global.slice(global.indexOf('@container (max-width: 479px)'));

  it('lets the status shrink beside the field', () => {
    expect(bar).toMatch(/\.bar-status\s*\{\s*flex:\s*0 1 auto;[^}]*min-width:\s*0;/);
  });

  it('keeps the target of the next input out of the row, so it takes no width from the field', () => {
    expect(bar).toMatch(/\.bar-target\s*\{\s*position:\s*absolute;/);
  });

  it('lays the command that lets the order go into the field, big enough to hit and without text under it', () => {
    expect(bar).toMatch(/\.bar-unbind\.icon-command\s*\{[^}]*width:\s*var\(--controlHeight\);[^}]*height:\s*var\(--controlHeight\);/);
    expect(bar).toMatch(/\.bar \.bar-field\.bar-field\.bar-field-unbindable\s*\{\s*padding-inline-end:\s*calc\(var\(--controlHeight\) \+ var\(--spaceMd\)\);/);
  });

  it('keeps a minimum width of the field while it takes input', () => {
    expect(global).toMatch(/app-bar \.kc-bar-row > input\.bar-field:enabled\s*\{\s*min-width:\s*calc\(var\(--controlHeight\) \* 2\);/);
  });

  it('gives that width up in a narrow bar that asks for consent or records, and narrows the level meter', () => {
    expect(narrow).toMatch(
      /\.kc-bar-row:has\(app-inserted-values-confirm, \.kc-bar-level\) > input\.bar-field\s*\{\s*min-width:\s*0;/,
    );
    expect(narrow).toMatch(/\.kc-bar-level-bar\s*\{\s*width:\s*var\(--spaceXs\);/);
  });
});
