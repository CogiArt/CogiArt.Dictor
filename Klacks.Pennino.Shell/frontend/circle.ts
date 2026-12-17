// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Behaviour of the floating circle: a click toggles the text window, a mouse move beyond a small threshold with the
 * primary button held starts a native window drag instead. Talks only to the two shell commands granted to this window.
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
const PRIMARY_BUTTON = 0;
const TOGGLE_COMMAND = 'circle_toggle';
const START_DRAG_COMMAND = 'circle_start_drag';

let pressX = 0;
let pressY = 0;
let pressed = false;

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
  invoke(TOGGLE_COMMAND);
}

window.addEventListener('mousedown', onMouseDown);
window.addEventListener('mousemove', onMouseMove);
window.addEventListener('mouseup', onMouseUp);
window.addEventListener('contextmenu', (event) => event.preventDefault());

export {};
