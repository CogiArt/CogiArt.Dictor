// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { SlideBullet } from './slide-bullet.interface';
import { SlideColumn } from './slide-column.interface';
import { SlideLayout } from './slide-layout.type';

export interface Slide {
  readonly layout: SlideLayout;
  readonly title: string;
  readonly subtitle?: string;
  readonly bullets?: readonly SlideBullet[];
  readonly left?: SlideColumn;
  readonly right?: SlideColumn;
  readonly columns?: readonly string[];
  readonly rows?: readonly (readonly (string | null)[])[];
  readonly notes?: string;
}
