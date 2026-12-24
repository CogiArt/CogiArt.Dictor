// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * How to connect a tool to Dictor, shown in the settings card "External AI tools (MCP)": the address (with a copy command; the page's
 * own origin on a server, where the notes about 127.0.0.1 and the port are left out), that
 * only tools on this computer can connect (not ChatGPT or claude.ai), 127.0.0.1 instead of localhost, that the port of an
 * address that is not the page's own may have to be changed by hand, and two guides that start closed: Claude Code (the key from the environment variable DICTOR_MCP_KEY, never the
 * project scope) and Claude Desktop through the bridge mcp-remote (needs Node.js; the key then stands in plain text in its
 * configuration file; --allow-http when refused). Both guides are marked as not yet checked with a real tool. The snippets come
 * from the language files with the address as their only parameter: where the key goes there is a variable or a placeholder,
 * never the key itself.
 * @param copyState - Whether the last copy of the address worked
 */
import { ChangeDetectionStrategy, Component, inject, signal, isDevMode } from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { TranslateModule } from '@ngx-translate/core';
import { SessionService } from '../../../application/session/session.service';
import { MCP_PORT } from '../../../domain/constants/mcp.constants';
import { isMcpPortAssumed, mcpBaseUrl } from '../../../domain/helpers/mcp-base-url.helper';
import { CopyState } from '../../shared/clipboard/copy-state.type';
import { copyText } from '../../shared/clipboard/copy-text.helper';
import { COMMAND_ICONS } from '../../shared/icon-command/command-icons.constants';
import { IconCommandDirective } from '../../shared/icon-command/icon-command.directive';

@Component({
  selector: 'app-mcp-connect-instructions',
  imports: [TranslateModule, FaIconComponent, IconCommandDirective],
  templateUrl: './mcp-connect-instructions.component.html',
  styleUrl: './mcp-connect-instructions.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class McpConnectInstructionsComponent {
  readonly icons = COMMAND_ICONS;
  readonly serverMode = inject(SessionService).serverMode;
  readonly address = `${mcpBaseUrl(window.location, isDevMode())}/mcp`;
  readonly portAssumed = isMcpPortAssumed(window.location, isDevMode());
  readonly snippetParams = { url: this.address, port: MCP_PORT };
  readonly copyState = signal<CopyState>('idle');

  copyAddress(): void {
    this.copyState.set('idle');
    void copyText(this.address).then((copied) => this.copyState.set(copied ? 'copied' : 'failed'));
  }
}
