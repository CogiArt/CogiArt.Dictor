// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Says whether the formatted view of a Markdown text (kc-markdown) may hide something of the file, in doubt yes: the text holds a
 * character that the view can drop with its content (links, tables, quotes, code), an indented line (the indentation is dropped),
 * or the characters that the view shows are not those of the file. In that comparison only a bullet mark (- or *) and the marks of
 * plain **bold** may be missing, because the page shows them as a list and as bold; a bullet before a digit still counts as hidden,
 * it may be a minus. White space is not compared.
 * @param text - The Markdown text as it is in the file
 */
import { KcMarkdownBlock, KcMarkdownRun, parseKcMarkdown } from '@cogiart/common/markdown';

const DROPPING_CHARACTER = /[[|>`~]/;
const INDENTED_LINE = /^[^\S\r\n]+\S/m;
const BULLET_MARK = /^[-*]\s+(?=[^\s\d])/;
const PLAIN_BOLD = /(?<!\S)\*\*(?=[\p{L}\p{N}])([^*]+)\*\*(?![\p{L}\p{N}*])/gu;
const LINE_BREAK = /\r\n?|\n/;
const WHITE_SPACE = /\s+/g;

const textOf = (runs: readonly KcMarkdownRun[]): string => runs.map((run) => run.text).join('');

const shownText = (block: KcMarkdownBlock): string =>
  block.items.map((item, index) => (block.kind === 'numbers' ? `${block.start + index}.` : '') + textOf(item)).join('');

const expectedLine = (line: string): string => line.replace(BULLET_MARK, '').replace(PLAIN_BOLD, '$1');

export const mayHideText = (text: string): boolean => {
  if (DROPPING_CHARACTER.test(text) || INDENTED_LINE.test(text)) return true;
  const shown = parseKcMarkdown(text).map(shownText).join('');
  const expected = text.split(LINE_BREAK).map(expectedLine).join('');
  return shown.replace(WHITE_SPACE, '') !== expected.replace(WHITE_SPACE, '');
};
