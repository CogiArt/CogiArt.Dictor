// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The rules of a text another app's bar hands over to Dictor's one-line field, without DOM or network.
 * singleLineRuns replaces line breaks by a space, because a one-line input would drop them and glue the words together.
 * foreignRuns marks every run as Foreign, for a text that is not proven to come from this computer.
 * receiveRefusal says why the bar cannot take the text now, or null.
 * @param runs - Ordered runs of the handed-over text
 * @param target - What the bar knows about itself at the moment of the question
 */
import { KcBarOrigin, KcBarRun, KcHandOverRefusal } from '@cogiart/common/bar';

const LINE_BREAK = /\r\n|\r|\n|\u2028|\u2029/g;
const SPACE = ' ';

export interface BarReceiveTarget {
  readonly signedIn: boolean;
  readonly sessionKnown: boolean;
  /** The order can be sent: the writing model is known, and without one the templates are too. */
  readonly ready: boolean;
  /** An order or a recording is running, or the field, the files or a question hold something of the owner. */
  readonly occupied: boolean;
  readonly length: number;
  readonly maxLength: number;
}

export function singleLineRuns(runs: readonly KcBarRun[]): KcBarRun[] {
  return runs.map((run) => ({ origin: run.origin, text: run.text.replace(LINE_BREAK, SPACE) }));
}

export function foreignRuns(runs: readonly KcBarRun[]): KcBarRun[] {
  return runs.map((run) => ({ origin: KcBarOrigin.FOREIGN, text: run.text }));
}

export function receiveRefusal(target: BarReceiveTarget): KcHandOverRefusal | null {
  if (!target.signedIn) return target.sessionKnown ? 'signed-out' : 'not-ready';
  if (target.occupied) return 'busy';
  if (target.length > target.maxLength) return 'too-long';
  return target.ready ? null : 'not-ready';
}
