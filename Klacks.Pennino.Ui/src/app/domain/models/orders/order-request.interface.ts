// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

export interface OrderRequest {
  readonly templateKey: string;
  readonly subject: string;
  readonly sender: string;
  readonly recipient: string;
  readonly place: string;
  readonly salutation: string;
  readonly closing: string;
  readonly signature: string;
  readonly useModel: boolean;
  readonly text: string;
}
