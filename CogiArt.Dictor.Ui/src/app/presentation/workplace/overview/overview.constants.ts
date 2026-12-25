// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import {
  faChartColumn,
  faCircleCheck,
  faCircleQuestion,
  faFileCircleCheck,
  faFileLines,
  faPenNib,
  faWandMagicSparkles,
} from '@fortawesome/free-solid-svg-icons';
import type { KcDayChartKeys } from '@cogiart/common/overview';

export const OVERVIEW_ICONS = {
  waiting: faFileCircleCheck,
  unfinished: faPenNib,
  questions: faCircleQuestion,
  approved: faCircleCheck,
  model: faWandMagicSparkles,
  chart: faChartColumn,
  recent: faFileLines,
} as const;

export const OVERVIEW_CHART_KEYS: KcDayChartKeys = {
  caption: 'overview.chart.title',
  day: 'overview.chart.day',
  count: 'overview.chart.jobs',
  today: 'overview.chart.today',
  none: 'overview.chart.bar-none',
  one: 'overview.chart.bar-one',
  many: 'overview.chart.bar-many',
};
