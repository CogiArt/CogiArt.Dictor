// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Which role the bar shows and where its text goes (provided by the bar). The shared guessRole reads only the person's own words,
 * only roles the client shell reports as answering and taking text are available, and in a plain browser there are none, so nothing
 * ever changes. While typing only the icon follows the guess; a click chooses the next role after the shown one, and that choice
 * beats the guess until the text is sent or emptied. During an input-method composition no new result is applied.
 * @param shown - The role whose icon and colour the bar shows
 * @param shownName - The name of the other app while its role is shown, otherwise null (the app shows its own role text)
 * @param available - The roles a text can go to, the own one first
 * @param clickable - The roles a click on the icon goes through: every role the shell can switch to, or without that
 *   ability of the shell the available ones; the own one first
 * @param next - The role after the shown one among the clickable ones
 * @param runs - Ordered runs of the field text
 * @param locked - Something is open in Dictor, so typing changes nothing
 */
import { computed, inject, Injectable, signal } from '@angular/core';
import { guessRole, KcBarRole, KcBarRoleName, KcBarRun, KcHandOverService } from '@cogiart/common/bar';
import { KcShellBridgeService } from '@cogiart/common/core';

@Injectable()
export class BarRoleController {
  private readonly bridge = inject(KcShellBridgeService);
  private readonly manual = signal<KcBarRoleName | null>(null);
  private readonly guessed = signal<KcBarRoleName>(KcBarRole.WRITE);
  private readonly composing = signal(false);

  private readonly handOver = inject(KcHandOverService);

  readonly available = this.handOver.availableRoles;
  readonly switchable = this.handOver.switchableRoles;
  readonly clickable = computed(() => (this.switchable().length > 0 ? this.switchable() : this.available()));
  readonly shown = this.guessed.asReadonly();
  private readonly own = computed<KcBarRoleName>(() => this.bridge.self() ?? KcBarRole.WRITE);
  readonly shownName = computed(() => {
    const shown = this.shown();
    if (shown === this.own()) return null;
    return this.bridge.roles()?.find((entry) => entry.role === shown)?.name ?? null;
  });

  setComposing(composing: boolean): void {
    this.composing.set(composing);
  }

  observe(runs: readonly KcBarRun[], locked: boolean): void {
    if (this.composing()) return;
    this.guessed.set(this.guess(runs, locked, false));
  }

  targetAtSend(runs: readonly KcBarRun[], locked: boolean): KcBarRoleName | null {
    const role = this.guess(runs, locked, true);
    return role === this.own() ? null : role;
  }

  next(): KcBarRoleName {
    const roles = this.clickable();
    return roles[(roles.indexOf(this.shown()) + 1) % roles.length];
  }

  isOwn(role: KcBarRoleName): boolean {
    return role === this.own();
  }

  choose(role: KcBarRoleName): void {
    this.manual.set(role);
    this.guessed.set(role);
  }

  keepOwn(): void {
    this.choose(this.own());
  }

  forgetChoice(): void {
    this.manual.set(null);
  }

  showOwn(): void {
    this.manual.set(null);
    this.guessed.set(this.own());
  }

  private guess(runs: readonly KcBarRun[], locked: boolean, atSend: boolean): KcBarRoleName {
    return guessRole(runs, { current: this.own(), locked, manual: this.manual(), atSend }, this.available()).role;
  }
}
