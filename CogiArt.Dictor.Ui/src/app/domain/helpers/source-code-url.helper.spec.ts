// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { DEV_BUILD_KEY } from '../constants/build-info.constants';
import { SOURCE_CODE_URL } from '../constants/source-code.constants';
import { toSourceCodeUrl } from './source-code-url.helper';

describe('toSourceCodeUrl', () => {
  it('links a development build to the repository', () => {
    expect(toSourceCodeUrl(SOURCE_CODE_URL, { version: '0.0.0', buildKey: DEV_BUILD_KEY })).toBe(SOURCE_CODE_URL);
  });

  it('links a release build to exactly the commit it was built from', () => {
    expect(toSourceCodeUrl(SOURCE_CODE_URL, { version: '1.2.3', buildKey: 'abc123' })).toBe(`${SOURCE_CODE_URL}/tree/abc123`);
  });
});
