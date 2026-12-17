// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { ThemeOption } from '../models/preferences/theme-option.interface';

export const THEME_OPTIONS: readonly ThemeOption[] = [
  { value: 'light', labelKey: 'theme.light' },
  { value: 'dark', labelKey: 'theme.dark' },
];
