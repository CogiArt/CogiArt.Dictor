// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

export interface Profile {
  readonly sender: string;
  readonly place: string;
  readonly country: string;
  readonly signature: string;
  readonly language: string;
}
