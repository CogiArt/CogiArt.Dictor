// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { NO_ERRORS_SCHEMA, signal, Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { TranslateModule } from '@ngx-translate/core';
import { SessionService } from '../../../application/session/session.service';
import { englishTranslation, useEnglish } from '../../../testing/translation.testing';
import { McpConnectInstructionsComponent } from './mcp-connect-instructions.component';
import { SecuritySettingsComponent } from './security-settings.component';

describe('Settings cards on a server install', () => {
  const serverMode = signal(false);
  const signInAtHouse = signal(false);

  const render = (component: Type<unknown>): ((selector: string) => string | null) => {
    const fixture = TestBed.createComponent(component);
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    return (selector) => element.querySelector(selector)?.textContent?.replace(/\s+/g, ' ').trim() ?? null;
  };

  beforeEach(() => {
    serverMode.set(false);
    signInAtHouse.set(false);
    TestBed.configureTestingModule({
      providers: [englishTranslation(), { provide: SessionService, useValue: { serverMode, signInAtHouse } }],
    });
    TestBed.overrideComponent(SecuritySettingsComponent, { set: { imports: [TranslateModule], schemas: [NO_ERRORS_SCHEMA] } });
    useEnglish();
  });

  it('explains the connection of a tool without the notes about this computer', () => {
    serverMode.set(true);

    const text = render(McpConnectInstructionsComponent);

    expect(text('#mcp-connect-local-only')).toContain('Dictor offers no sign-in by OAuth.');
    expect(text('#mcp-connect-loopback')).toBeNull();
    expect(text('#mcp-connect-port')).toBeNull();
    expect(text('#mcp-connect-desktop-allow-http')).toBeNull();
  });

  it('keeps the notes about this computer on a local install', () => {
    const text = render(McpConnectInstructionsComponent);

    expect(text('#mcp-connect-local-only')).toContain('only on this computer');
    expect(text('#mcp-connect-loopback')).not.toBeNull();
    expect(text('#mcp-connect-port')).not.toBeNull();
    expect(text('#mcp-connect-desktop-allow-http')).not.toBeNull();
  });

  it('says that every sign-in on a server needs the code of the app', () => {
    serverMode.set(true);

    expect(render(SecuritySettingsComponent)('#settings-security-intro')).toContain('On a server every sign-in also needs the code');
  });

  it('keeps only the log where the owner signs in with the shared sign-in', () => {
    const own = render(SecuritySettingsComponent);
    expect(own('#settings-password-card')).not.toBeNull();
    expect(own('#settings-totp-card')).not.toBeNull();

    signInAtHouse.set(true);
    const atHouse = render(SecuritySettingsComponent);

    expect(atHouse('#settings-security-intro')).toContain('You sign in with the shared sign-in');
    expect(atHouse('#settings-password-card')).toBeNull();
    expect(atHouse('#settings-totp-card')).toBeNull();
    expect(atHouse('#settings-sign-in-log-card')).not.toBeNull();
  });

  it('says that the password is enough on a local install', () => {
    expect(render(SecuritySettingsComponent)('#settings-security-intro')).toContain('On this computer the password is enough');
  });
});
