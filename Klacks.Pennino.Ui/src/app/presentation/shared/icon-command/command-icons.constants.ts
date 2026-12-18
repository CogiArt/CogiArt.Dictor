// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The one vocabulary of command symbols of Pennino: one meaning, one symbol, and a symbol never stands for two meanings.
 * - release: a check in a circle; files the draft bound to its hash and starts the download
 * - revise: a pen; sends a revision of the text
 * - discard: a bin; discards the draft (after an in-page confirm)
 * - download: an arrow into a tray; downloads the filed file (Word, Excel, PowerPoint or Markdown)
 * - confirm / cancel: a check and a cross; answer an in-page question
 * - test: a plug; makes the one test call to the model
 * - save: a floppy disk; stores the settings
 * - detach: a cross in a circle; removes an attachment from a message before it is sent
 * - add: a plus; creates a new entry (a key for an external AI tool)
 * - copy: two sheets; copies a text to the clipboard
 * - revoke: a ban sign; revokes a key for an external AI tool (after an in-page confirm)
 * - open: a square with an arrow out of it; opens the full draft page of an order in the normal window (from the chat panel)
 */
import {
  faBan,
  faCheck,
  faCircleCheck,
  faCircleXmark,
  faCopy,
  faDownload,
  faFloppyDisk,
  faPen,
  faPlug,
  faPlus,
  faTrash,
  faUpRightFromSquare,
  faXmark,
} from '@fortawesome/free-solid-svg-icons';

export const COMMAND_ICONS = {
  release: faCircleCheck,
  revise: faPen,
  discard: faTrash,
  download: faDownload,
  confirm: faCheck,
  cancel: faXmark,
  test: faPlug,
  save: faFloppyDisk,
  detach: faCircleXmark,
  add: faPlus,
  copy: faCopy,
  revoke: faBan,
  open: faUpRightFromSquare,
} as const;
