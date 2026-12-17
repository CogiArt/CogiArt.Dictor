// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Behaviour of the floating circle: one click opens the input bar; a mouse move beyond a small threshold with the primary
 * button held starts a native window drag instead (a drag never opens the bar). There is no double click. The shell shows
 * its state on the circle through penninoCircle.setState (idle, opening, unreachable), which sets a style and the tooltip.
 * Talks only to the two shell commands granted to this window.
 */

interface TauriInternals {
  invoke(command: string, args?: Record<string, unknown>): Promise<unknown>;
}

type CircleState = 'idle' | 'opening' | 'unreachable';

interface CircleApi {
  setState(state: CircleState): void;
}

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
const CIRCLE_ELEMENT_ID = 'circle';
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

function setState(state: CircleState): void {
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
  invoke(OPEN_BAR_COMMAND);
}

window.penninoCircle = { setState };
window.addEventListener('mousedown', onMouseDown);
window.addEventListener('mousemove', onMouseMove);
window.addEventListener('mouseup', onMouseUp);
window.addEventListener('contextmenu', (event) => event.preventDefault());

export {};
