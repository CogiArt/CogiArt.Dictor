// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Copies the static files of the circle page (HTML, CSS) from frontend/ into dist/, next to the compiled script.
 */
import { copyFileSync, mkdirSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = dirname(fileURLToPath(import.meta.url));
const source = join(root, 'frontend');
const target = join(root, 'dist');
const staticFiles = ['index.html', 'circle.css'];

mkdirSync(target, { recursive: true });
for (const file of staticFiles) {
  copyFileSync(join(source, file), join(target, file));
}
