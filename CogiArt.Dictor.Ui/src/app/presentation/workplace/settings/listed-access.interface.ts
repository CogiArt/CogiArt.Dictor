// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/** What Dictor reads of an access for external AI tools inside a frame: enough to name it, never any part of its token. */
export interface ListedAccess {
  readonly id: string;
  readonly label: string;
  readonly state: string;
}
