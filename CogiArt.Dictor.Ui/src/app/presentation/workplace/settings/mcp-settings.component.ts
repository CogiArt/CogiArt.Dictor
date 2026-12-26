// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Section "External AI tools (MCP)" of the settings page: the token card of CogiArt.Common (what a connected tool can do and never can,
 * who receives the data, the two scopes, create a token and see it once, the list with revoke, connection examples with a placeholder)
 * and Dictor's own instructions to connect Claude Code and Claude Desktop. Creating a token needs a fresh sign-in: when the API asks
 * for it, the step-up panel opens above the card (McpTokenStepUpService) and, once confirmed, says to create the token and puts the button in view. The token
 * itself never passes through Dictor's code. Leaving the page closes an open panel.
 * The card and the instructions are folded ("for experts"); whether an access is active, and of which reach, stands outside.
 * @param access - What the token card says about its tokens; null before it said anything
 * @param steppedUp - True after a confirmed step-up, until the next one is asked for
 */
import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, inject, signal, viewChild } from '@angular/core';
import { TranslateModule } from '@ngx-translate/core';
import { KC_FRAME_OUTSIDE, KcSectionHeaderComponent, KcSettingsCardComponent } from '@cogiart/common/frame';
import { KC_MCP_PUBLIC_BASE_URL, KcMcpTokenCardComponent } from '@cogiart/common/mcp';
import { McpTokenStepUpService } from '../../../application/session/mcp-token-step-up.service';
import { StepUpPanelComponent } from '../../shared/step-up-panel/step-up-panel.component';
import { FramedMcpCardComponent } from './framed-mcp-card.component';
import { McpConnectInstructionsComponent } from './mcp-connect-instructions.component';

type TokenAccess = Parameters<Parameters<KcMcpTokenCardComponent['access']['subscribe']>[0]>[0];

@Component({
  selector: 'app-mcp-settings',
  imports: [FramedMcpCardComponent, KcSectionHeaderComponent, KcSettingsCardComponent, TranslateModule, KcMcpTokenCardComponent, McpConnectInstructionsComponent, StepUpPanelComponent],
  templateUrl: './mcp-settings.component.html',
  styleUrl: './mcp-settings.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class McpSettingsComponent {
  private readonly stepUp = inject(McpTokenStepUpService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  /** Inside a frame around several apps an access is given only on Dictor's own page. */
  protected readonly framed = inject(KC_FRAME_OUTSIDE, { optional: true }) !== null;
  readonly stepUpRequested = this.stepUp.requested;
  private readonly fold = viewChild<KcSectionHeaderComponent>('fold');
  readonly steppedUp = signal(false);
  readonly access = signal<TokenAccess | null>(null);
  protected readonly publicBaseUrl = inject(KC_MCP_PUBLIC_BASE_URL);

  constructor() {
    inject(DestroyRef).onDestroy(() => this.stepUp.close());
  }

  unfold(): void {
    this.fold()?.unfold();
  }

  confirmed(): void {
    this.stepUp.close();
    this.steppedUp.set(true);
    // The button that is still to press comes into view, with the answer above it.
    setTimeout(() => {
      const host = this.host.nativeElement;
      host.querySelector('#settings-mcp-stepped-up')?.scrollIntoView?.({ block: 'start' });
      host.querySelector<HTMLButtonElement>('#kc-mcp-create-button')?.focus({ preventScroll: true });
    });
  }

  cancelled(): void {
    this.stepUp.close();
    this.steppedUp.set(false);
  }
}
