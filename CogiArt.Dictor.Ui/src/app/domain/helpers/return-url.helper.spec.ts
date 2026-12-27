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

  it.each(['/modal/confirm?ref=run-1&back=1', '/modal/confirm?ref=run-1&whole=1&back=1', '/modal/confirm?id=request-1&ref=run-1&window=1&back=1'])(
    'keeps the way back to the confirmation %s',
    (url) => {
      expect(safeReturnUrl(url)).toBe(url);
    },
  );

  it.each([
    '/modal/confirm',
    '/modal/confirm?ref=run-1&whole=1',
    '/modal/confirm?ref=run-1&back=1&returnUrl=/x',
    '/modal/confirm?ref=run-1&back=1#x',
    '/modal/confirm/?ref=run-1&back=1',
    '/Modal/Confirm?ref=run-1&back=1',
    '/modal%2Fconfirm?ref=run-1&back=1',
    '/modal/confirm?ref=a%2Fb&back=1',
    '//evil.example/modal/confirm?ref=run-1&back=1',
    'https://evil.example/modal/confirm?ref=run-1&back=1',
  ])('leads the other form %s to the start page', (url) => {
    expect(safeReturnUrl(url)).toBe('/overview');
  });
});
