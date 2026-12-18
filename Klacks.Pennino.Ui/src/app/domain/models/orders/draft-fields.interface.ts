// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { OfferPosition } from './offer-position.interface';
import { Sheet } from './sheet.interface';
import { Slide } from './slide.interface';

export interface DraftFields {
  readonly subject?: string;
  readonly title?: string;
  readonly recipient?: string;
  readonly salutation?: string;
  readonly closing?: string;
  readonly currency?: string;
  readonly validUntil?: string;
  readonly paymentTerms?: string;
  readonly positions?: readonly OfferPosition[];
  readonly total?: number;
  readonly sheets?: readonly Sheet[];
  readonly subtitle?: string;
  readonly slides?: readonly Slide[];
  readonly language?: string;
  readonly totalText?: string;
  readonly languageFallback?: string;
  readonly languageExpected?: string;
}
