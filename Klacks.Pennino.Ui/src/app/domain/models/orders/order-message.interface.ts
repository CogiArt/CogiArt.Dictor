// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

export interface OrderMessage {
  readonly round: number;
  readonly text: string;
  readonly createdUtc: string;
}
