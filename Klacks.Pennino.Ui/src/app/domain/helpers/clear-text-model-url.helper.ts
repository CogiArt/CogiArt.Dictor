// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Tells whether a model base URL sends the API key and the texts unencrypted through a network: plain http to a host that is not
 * this computer (127.0.0.0/8, ::1, localhost). Such an address stays allowed (a model in the own network is wanted); the settings
 * page only warns. An unreadable URL never counts.
 * @param baseUrl - The base URL typed into the model settings
 */
const PLAIN_HTTP = 'http:';
const LOCALHOST = 'localhost';
const IPV6_LOOPBACK = '[::1]';
const IPV4_LOOPBACK = /^127\.\d{1,3}\.\d{1,3}\.\d{1,3}$/;

export function sendsKeyInClearText(baseUrl: string): boolean {
  try {
    const url = new URL(baseUrl.trim());
    if (url.protocol !== PLAIN_HTTP) return false;
    const host = url.hostname.toLowerCase();
    return host !== LOCALHOST && host !== IPV6_LOOPBACK && !IPV4_LOOPBACK.test(host);
  } catch {
    return false;
  }
}
