// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Builds the body of the sign-in request of the CogiArt.Common sign-in kit from the password and the one second-factor field: six digits
 * (spaces ignored) are the authenticator code, anything else typed there is a recovery code, an empty field sends neither.
 * @param password - The owner's password, sent unchanged
 * @param secondFactor - What the owner typed into the code field, if the sign-in asks for it
 */
import { LoginRequest } from '../models/session/login-request.interface';

const AUTHENTICATOR_CODE = /^\d{6}$/;
const SPACES = /\s+/g;

export function loginRequest(password: string, secondFactor?: string): LoginRequest {
  const typed = (secondFactor ?? '').replace(SPACES, '');
  if (typed === '') return { password };
  return AUTHENTICATOR_CODE.test(typed) ? { password, code: typed } : { password, recoveryCode: typed };
}
