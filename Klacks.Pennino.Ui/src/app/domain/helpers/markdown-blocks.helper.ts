// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Splits a Markdown text into display blocks for the safe preview: headings (# to ######), paragraphs, bullet and numbered lists,
 * quotes, fenced code, tables (kept as raw rows) and rules. Inline marks stay as written text; nothing is turned into HTML, so a
 * link or a tag in the text is shown, never followed or run.
 * @param text - The Markdown body of a draft
 */
import { MarkdownBlock } from '../models/markdown/markdown-block.interface';
import { MarkdownBlockKind } from '../models/markdown/markdown-block-kind.type';

const HEADING = /^(#{1,6})\s+(.*)$/;
const BULLET = /^\s*[-*+]\s+(.*)$/;
const NUMBERED = /^\s*\d+[.)]\s+(.*)$/;
const QUOTE = /^>\s?(.*)$/;
const FENCE = /^\s*(```|~~~)/;
const TABLE_ROW = /^\s*\|.*\|\s*$/;
const RULE = /^\s*([-*_])(\s*\1){2,}\s*$/;
const NO_LEVEL = 0;

const block = (kind: MarkdownBlockKind, lines: readonly string[], level = NO_LEVEL): MarkdownBlock => ({ kind, level, lines });

function listKind(line: string): { kind: MarkdownBlockKind; item: string } | null {
  const bullet = BULLET.exec(line);
  if (bullet) return { kind: 'bullets', item: bullet[1] };
  const numbered = NUMBERED.exec(line);
  return numbered ? { kind: 'numbers', item: numbered[1] } : null;
}

export function markdownBlocks(text: string): MarkdownBlock[] {
  const lines = text.replace(/\r\n?/g, '\n').split('\n');
  const blocks: MarkdownBlock[] = [];
  let index = 0;
  while (index < lines.length) {
    const line = lines[index];
    if (line.trim() === '') {
      index++;
      continue;
    }
    const fence = FENCE.exec(line);
    if (fence) {
      const code: string[] = [];
      index++;
      while (index < lines.length && !lines[index].trim().startsWith(fence[1])) code.push(lines[index++]);
      index++;
      blocks.push(block('code', code));
      continue;
    }
    const heading = HEADING.exec(line);
    if (heading) {
      blocks.push(block('heading', [heading[2].trim()], heading[1].length));
      index++;
      continue;
    }
    if (RULE.test(line)) {
      blocks.push(block('rule', []));
      index++;
      continue;
    }
    if (TABLE_ROW.test(line)) {
      const rows: string[] = [];
      while (index < lines.length && TABLE_ROW.test(lines[index])) rows.push(lines[index++].trim());
      blocks.push(block('table', rows));
      continue;
    }
    if (QUOTE.test(line)) {
      const quoted: string[] = [];
      for (let match = QUOTE.exec(lines[index] ?? ''); match && index < lines.length; match = QUOTE.exec(lines[index] ?? '')) {
        quoted.push(match[1]);
        index++;
      }
      blocks.push(block('quote', quoted));
      continue;
    }
    const first = listKind(line);
    if (first) {
      const items: string[] = [];
      for (let entry = listKind(line); entry && entry.kind === first.kind; entry = index < lines.length ? listKind(lines[index]) : null) {
        items.push(entry.item);
        index++;
      }
      blocks.push(block(first.kind, items));
      continue;
    }
    const paragraph: string[] = [];
    while (
      index < lines.length &&
      lines[index].trim() !== '' &&
      !HEADING.test(lines[index]) &&
      !FENCE.test(lines[index]) &&
      !TABLE_ROW.test(lines[index]) &&
      !QUOTE.test(lines[index]) &&
      listKind(lines[index]) === null
    ) {
      paragraph.push(lines[index++].trim());
    }
    blocks.push(block('paragraph', paragraph));
  }
  return blocks;
}
