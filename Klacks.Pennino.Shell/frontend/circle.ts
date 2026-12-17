// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Behaviour of the floating circle: a single click toggles the answer window, a double click turns the circle into the
 * input bar, a mouse move beyond a small threshold with the primary button held starts a native window drag instead.
 * Clicks are counted here (not with the dblclick event): a click waits CLICK_DELAY_MS for a second one, so a double click
 * is never also taken as a single click. Talks only to the three shell commands granted to this window.
 */

interface TauriInternals {
  invoke(command: string, args?: Record<string, unknown>): Promise<unknown>;
}

declare global {
  interface Window {
    __TAURI_INTERNALS__: TauriInternals;
  }
}

const DRAG_THRESHOLD_PX = 4;
const CLICK_DELAY_MS = 250;
const PRIMARY_BUTTON = 0;
const TOGGLE_COMMAND = 'circle_toggle';
const OPEN_BAR_COMMAND = 'circle_open_bar';
const START_DRAG_COMMAND = 'circle_start_drag';

let pressX = 0;
let pressY = 0;
let pressed = false;
let pendingClick: number | null = null;

function invoke(command: string): void {
  window.__TAURI_INTERNALS__.invoke(command).catch((error: unknown) => console.error(command, error));
}

function onMouseDown(event: MouseEvent): void {
  if (event.button !== PRIMARY_BUTTON) {
    return;
  }
  pressed = true;
  pressX = event.screenX;
  pressY = event.screenY;
}

function onMouseMove(event: MouseEvent): void {
  if (!pressed) {
    return;
  }
  const moved = Math.hypot(event.screenX - pressX, event.screenY - pressY);
  if (moved >= DRAG_THRESHOLD_PX) {
    pressed = false;
    invoke(START_DRAG_COMMAND);
  }
}

function onMouseUp(event: MouseEvent): void {
  if (event.button !== PRIMARY_BUTTON || !pressed) {
    return;
  }
  pressed = false;
  if (pendingClick !== null) {
    window.clearTimeout(pendingClick);
    pendingClick = null;
    invoke(OPEN_BAR_COMMAND);
    return;
  }
  pendingClick = window.setTimeout(() => {
    pendingClick = null;
    invoke(TOGGLE_COMMAND);
  }, CLICK_DELAY_MS);
}

window.addEventListener('mousedown', onMouseDown);
window.addEventListener('mousemove', onMouseMove);
window.addEventListener('mouseup', onMouseUp);
window.addEventListener('contextmenu', (event) => event.preventDefault());

export {};
