// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Section "External AI tools (MCP)" of the settings page: the token card of Klacks.Common (what a connected tool can do and never can,
 * who receives the data, the two scopes, create a token and see it once, the list with revoke, connection examples with a placeholder)
 * and Pennino's own instructions to connect Claude Code and Claude Desktop. The token itself never passes through Pennino's code.
 */
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TranslateModule } from '@ngx-translate/core';
import { KcMcpTokenCardComponent } from '@klacks/common/mcp';
import { McpConnectInstructionsComponent } from './mcp-connect-instructions.component';

@Component({
  selector: 'app-mcp-settings',
  imports: [TranslateModule, KcMcpTokenCardComponent, McpConnectInstructionsComponent],
  templateUrl: './mcp-settings.component.html',
  styleUrl: './mcp-settings.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class McpSettingsComponent {}