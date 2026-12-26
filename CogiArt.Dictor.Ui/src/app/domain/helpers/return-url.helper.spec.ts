// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { isAuthPageUrl, safeReturnUrl } from './return-url.helper';

describe('return url and the page the house comes back to', () => {
  it.each(['/from-house', '/from-house/', '/FROM-HOUSE?x=1', '/from%2Dhouse', '/from-house#kc=value'])('never leads to %s', (page) => {
    expect(safeReturnUrl(page)).toBe('/overview');
  });

  it.each(['/from-house', '/from-house#kc=value', '/login', '/setup', '/modal/confirm?ref=draft-1'])('counts %s as a page of the sign-in, which nothing moves away', (page) => {
    expect(isAuthPageUrl(page)).toBe(true);
  });

  it('keeps a page of the app', () => {
    expect(safeReturnUrl('/orders/7?x=1')).toBe('/orders/7?x=1');
  });
});
