// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { SlideBullet } from './slide-bullet.interface';

export interface SlideColumn {
  readonly heading?: string;
  readonly bullets: readonly SlideBullet[];
}
