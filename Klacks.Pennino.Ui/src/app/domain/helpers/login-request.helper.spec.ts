// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { loginRequest } from './login-request.helper';

describe('loginRequest', () => {
  it('sends the password alone without a second factor', () => {
    expect(loginRequest('a long password')).toEqual({ password: 'a long password' });
    expect(loginRequest('a long password', '  ')).toEqual({ password: 'a long password' });
  });

  it('sends six digits as the authenticator code, spaces removed', () => {
    expect(loginRequest('a long password', '123 456')).toEqual({ password: 'a long password', code: '123456' });
  });

  it('sends anything else as a recovery code', () => {
    expect(loginRequest('a long password', 'ABCDE-FGHIJ')).toEqual({ password: 'a long password', recoveryCode: 'ABCDE-FGHIJ' });
    expect(loginRequest('a long password', '12345')).toEqual({ password: 'a long password', recoveryCode: '12345' });
  });

  it('never changes the password', () => {
    expect(loginRequest(' spaced password ', '123456').password).toBe(' spaced password ');
  });
});
