// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { addAttachments } from './attachment-check.helper';
import { fileSizeLabel } from './file-size.helper';

const file = (name: string, size = 10, lastModified = 1): File => new File([new Uint8Array(size)], name, { lastModified });

describe('addAttachments', () => {
  it('appends allowed files in their order and ignores a file that is already there', () => {
    const first = file('a.PDF');
    const check = addAttachments([first], [file('a.PDF'), file('b.md'), file('c.txt'), file('d.docx')]);

    expect(check.accepted.map((accepted) => accepted.name)).toEqual(['a.PDF', 'b.md', 'c.txt', 'd.docx']);
    expect(check.errorKey).toBeNull();
  });

  it('stops at the first refused file and names it', () => {
    const check = addAttachments([], [file('ok.txt'), file('bild.png'), file('later.txt')]);

    expect(check.accepted.map((accepted) => accepted.name)).toEqual(['ok.txt']);
    expect(check.errorKey).toBe('window.attach-wrong-type');
    expect(check.fileName).toBe('bild.png');
  });

  it('refuses a file without extension', () => {
    expect(addAttachments([], [file('README')]).errorKey).toBe('window.attach-wrong-type');
  });
});

describe('fileSizeLabel', () => {
  it('writes bytes, kilobytes and megabytes', () => {
    expect(fileSizeLabel(512)).toBe('512 B');
    expect(fileSizeLabel(2048)).toBe('2 KB');
    expect(fileSizeLabel(3 * 1024 * 1024 + 100000)).toBe('3.1 MB');
  });
});
