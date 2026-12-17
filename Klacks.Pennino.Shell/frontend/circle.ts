// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Behaviour of the floating circle: one click opens the input bar; a mouse move beyond a small threshold with the primary
 * button held starts a native window drag instead (a drag never opens the bar). There is no double click. The shell shows
 * its state on the circle through penninoCircle.setState (idle, opening, unreachable), which sets a style and the tooltip.
 * While the mouse is over the window a small gear badge shows at the top left of the circle; a click on it opens the settings
 * and never opens the bar or starts a drag (a press on the badge is not a press on the circle). The hover mark is a class on
 * the root element, set by mouse enter and move, cleared by mouse leave, by every state the shell sets and when the circle hands over to the bar (the window
 * is hidden under the cursor then and would keep a stale hover). Talks only to the three shell commands granted to this window.
 */

import type { CircleApi } from './circle-api.js';
import type { CircleState } from './circle-state.js';
import type { TauriInternals } from './tauri-internals.js';

declare global {
  interface Window {
    __TAURI_INTERNALS__: TauriInternals;
    penninoCircle: CircleApi;
  }
}

const DRAG_THRESHOLD_PX = 4;
const PRIMARY_BUTTON = 0;
const OPEN_BAR_COMMAND = 'circle_open_bar';
const START_DRAG_COMMAND = 'circle_start_drag';
const OPEN_SETTINGS_COMMAND = 'circle_open_settings';
const CIRCLE_ELEMENT_ID = 'circle';
const BADGE_ELEMENT_ID = 'settings-badge';
const HOVERED_CLASS = 'hovered';
const STATE_CLASSES: Record<CircleState, string | null> = { idle: null, opening: 'opening', unreachable: 'unreachable' };
const STATE_TITLES: Record<CircleState, string> = {
  idle: 'Pennino',
  opening: 'Pennino öffnet …',
  unreachable: 'Pennino-Server nicht erreichbar – klicken für einen neuen Versuch',
};

let pressX = 0;
let pressY = 0;
let pressed = false;

function invoke(command: string): void {
  window.__TAURI_INTERNALS__.invoke(command).catch((error: unknown) => console.error(command, error));
}

function setHovered(hovered: boolean): void {
  document.documentElement.classList.toggle(HOVERED_CLASS, hovered);
}

function onBadge(event: Event): boolean {
  const badge = document.getElementById(BADGE_ELEMENT_ID);
  return badge !== null && event.target instanceof Node && badge.contains(event.target);
}

function setState(state: CircleState): void {
  setHovered(false);
  const circle = document.getElementById(CIRCLE_ELEMENT_ID);
  if (circle === null || !(state in STATE_TITLES)) {
    return;
  }
  for (const name of Object.values(STATE_CLASSES)) {
    if (name !== null) {
      circle.classList.remove(name);
    }
  }
  const added = STATE_CLASSES[state];
  if (added !== null) {
    circle.classList.add(added);
  }
  circle.title = STATE_TITLES[state];
  circle.setAttribute('aria-label', STATE_TITLES[state]);
}

function onMouseDown(event: MouseEvent): void {
  if (event.button !== PRIMARY_BUTTON || onBadge(event)) {
    return;
  }
  pressed = true;
  pressX = event.screenX;
  pressY = event.screenY;
}

function onMouseMove(event: MouseEvent): void {
  if (!pressed) {
    setHovered(true);
    return;
  }
  const moved = Math.hypot(event.screenX - pressX, event.screenY - pressY);
  if (moved >= DRAG_THRESHOLD_PX) {
    pressed = false;
    setHovered(false);
    invoke(START_DRAG_COMMAND);
  }
}

function onMouseUp(event: MouseEvent): void {
  const wasPressed = pressed;
  pressed = false;
  if (event.button !== PRIMARY_BUTTON || !wasPressed || onBadge(event)) {
    return;
  }
  setHovered(false);
  invoke(OPEN_BAR_COMMAND);
}

function onBadgeClick(event: MouseEvent): void {
  if (event.button !== PRIMARY_BUTTON) {
    return;
  }
  event.stopPropagation();
  invoke(OPEN_SETTINGS_COMMAND);
}

window.penninoCircle = { setState };
window.addEventListener('mousedown', onMouseDown);
window.addEventListener('mousemove', onMouseMove);
window.addEventListener('mouseup', onMouseUp);
window.addEventListener('contextmenu', (event) => event.preventDefault());
document.documentElement.addEventListener('mouseenter', () => setHovered(true));
document.documentElement.addEventListener('mouseleave', () => setHovered(false));
document.getElementById(BADGE_ELEMENT_ID)?.addEventListener('click', onBadgeClick);

export {};
