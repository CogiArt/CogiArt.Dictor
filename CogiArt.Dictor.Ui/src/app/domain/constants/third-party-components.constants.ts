// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The direct dependencies of Dictor with their licence, as their own package metadata states it (npm package.json, NuGet nuspec,
 * Cargo.toml; @ngx-translate/core states "SEE LICENSE IN LICENSE" and is MIT). Checked 2026-12-17; update when a dependency changes.
 * The server list also names what the passkeys of the shared library bring (its THIRD-PARTY-NOTICES.txt).
 */
import { ThirdPartyComponent } from '../models/legal/third-party-component.interface';

export const WEB_COMPONENTS: readonly ThirdPartyComponent[] = [
  { name: 'Angular (@angular/common, compiler, core, forms, platform-browser, router)', version: '22.3.0', licence: 'MIT' },
  { name: '@fontsource/roboto', version: '5.3.0', licence: 'OFL-1.1' },
  { name: '@fortawesome/angular-fontawesome', version: '5.1.0', licence: 'MIT' },
  { name: '@fortawesome/free-solid-svg-icons', version: '6.7.2', licence: 'CC-BY-4.0 AND MIT' },
  { name: '@ng-bootstrap/ng-bootstrap', version: '21.0.0', licence: 'MIT' },
  { name: '@ngx-translate/core', version: '15.0.0', licence: 'MIT' },
  { name: '@popperjs/core', version: '2.11.8', licence: 'MIT' },
  { name: 'Bootstrap', version: '5.3.9', licence: 'MIT' },
  { name: 'PDF.js (pdfjs-dist)', version: '6.5.438', licence: 'Apache-2.0' },
  { name: 'RxJS', version: '7.8.2', licence: 'Apache-2.0' },
  { name: 'tslib', version: '2.9.1', licence: '0BSD' },
  { name: 'uqr', version: '0.1.3', licence: 'MIT' },
  { name: 'zone.js', version: '0.15.1', licence: 'MIT' },
];

export const SERVER_COMPONENTS: readonly ThirdPartyComponent[] = [
  { name: 'DocumentFormat.OpenXml', version: '3.1.1', licence: 'MIT' },
  { name: 'EFCore.NamingConventions', version: '10.0.1', licence: 'Apache-2.0' },
  { name: 'Fido2 (+ Fido2.Models)', version: '4.3.3', licence: 'MIT' },
  { name: 'libsodium', version: '1.0.20.1', licence: 'ISC' },
  { name: 'Microsoft.EntityFrameworkCore (+ Relational)', version: '10.0.15', licence: 'MIT' },
  { name: 'Microsoft.IdentityModel (Abstractions, JsonWebTokens, Logging, Tokens)', version: '8.2.0', licence: 'MIT' },
  { name: 'ModelContextProtocol', version: '2.4.0', licence: 'Apache-2.0' },
  { name: 'ModelContextProtocol.AspNetCore', version: '2.4.0', licence: 'Apache-2.0' },
  { name: 'ModelContextProtocol.Core', version: '2.4.0', licence: 'Apache-2.0' },
  { name: 'NSec.Cryptography', version: '25.4.0', licence: 'MIT' },
  { name: 'Npgsql.EntityFrameworkCore.PostgreSQL', version: '10.0.3', licence: 'PostgreSQL' },
  { name: 'PdfPig', version: '0.1.16', licence: 'Apache-2.0' },
];

export const SHELL_COMPONENTS: readonly ThirdPartyComponent[] = [
  { name: 'tauri', version: '2.13.1', licence: 'Apache-2.0 OR MIT' },
  { name: 'tauri-plugin-opener', version: '2.7.3', licence: 'Apache-2.0 OR MIT' },
  { name: 'serde', version: '1.0.230', licence: 'MIT OR Apache-2.0' },
  { name: 'serde_json', version: '1.0.157', licence: 'MIT OR Apache-2.0' },
  { name: 'url', version: '2.5.9', licence: 'MIT OR Apache-2.0' },
  { name: 'sha2', version: '0.11.3', licence: 'MIT OR Apache-2.0' },
  { name: 'getrandom', version: '0.3.4', licence: 'MIT OR Apache-2.0' },
];
