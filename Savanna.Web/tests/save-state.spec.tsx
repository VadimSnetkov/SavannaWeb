import { expect, test } from '@playwright/test';
import { JSDOM } from 'jsdom';
import React, { act } from 'react';
import { createRoot, type Root } from 'react-dom/client';
import App from '../src/App';
import type { Game } from '../src/models/game';

let dom: JSDOM;
let root: Root;
let game: Game;
let saved: Game | null;
let saveFails: boolean;
const originalFetch = globalThis.fetch;
const globals = ['window', 'document', 'navigator', 'HTMLElement', 'Event', 'IS_REACT_ACT_ENVIRONMENT'];
const descriptors = new Map(globals.map(name => [name, Object.getOwnPropertyDescriptor(globalThis, name)]));

/// Summary:
/// Dispatches a cancelable DOM event to check whether the app requests a close warning.
function wouldWarn() {
  const event = new dom.window.Event('beforeunload', { cancelable: true });
  dom.window.dispatchEvent(event);
  return event.defaultPrevented;
}

/// Summary:
/// Clicks the actual React button and waits for queued requests and state updates.
async function click(label: string) {
  const button = [...dom.window.document.querySelectorAll('button')].find(button =>
    button.textContent?.trim() === label || button.getAttribute('aria-label') === label);
  expect(button, `Button ${label}`).toBeTruthy();
  await act(async () => { button!.click(); });
}

test.beforeEach(async () => {
  dom = new JSDOM('<div id="root"></div>', { url: 'http://localhost:5173' });
  for (const name of globals) Object.defineProperty(globalThis, name, {
    configurable: true, writable: true,
    value: name === 'IS_REACT_ACT_ENVIRONMENT' ? true : (dom.window as unknown as Record<string, unknown>)[name],
  });
  dom.window.confirm = () => true;
  saved = null; saveFails = false;
  game = { id: 'game', width: 3, height: 3, round: 0, revision: 0, isRunning: false,
    roundDelayMilliseconds: 60_000, animals: [], warnings: [],
    species: [{ name: 'Antelope', symbol: 'a', spawnKey: 'A', isPredator: false, count: 0 }] };
  globalThis.fetch = async (input, init) => {
    const path = String(input); const method = init?.method ?? 'GET';
    if (path === '/api/saves' && method === 'GET') return Response.json([]);
    if (path === '/api/games' && method === 'POST') return Response.json(game);
    if (path.endsWith('/animals')) {
      game = { ...game, revision: game.revision + 1, animals: [{ id: 'animal', species: 'Antelope', row: 0, column: 0,
        health: 20, age: 0, offspringCount: 0, speed: 1, visionRange: 5 }] };
    } else if (path.endsWith('/step')) {
      game = { ...game, round: game.round + 1, revision: game.revision + 1 };
    } else if (path === '/api/saves' && method === 'POST') {
      if (saveFails) return Response.json({ title: 'Unavailable' }, { status: 503 });
      saved = structuredClone(game);
      return Response.json({ revision: game.revision, save: { id: 'save', name: 'My savanna', round: game.round,
        animalCounts: { Antelope: game.animals.length }, savedAt: new Date().toISOString() } });
    } else if (path.endsWith('/load')) {
      game = { ...structuredClone(saved!), id: 'loaded', revision: 0, isRunning: false };
    } else if (method === 'DELETE') return new Response(null, { status: 204 });
    return Response.json(game);
  };
  root = createRoot(dom.window.document.getElementById('root')!);
  await act(async () => { root.render(<App email="player@example.com" enabled onSignOut={() => undefined} />); });
});

test.afterEach(async () => {
  await act(async () => root.unmount());
  dom.window.close(); globalThis.fetch = originalFetch;
  for (const [name, descriptor] of descriptors) {
    if (descriptor) Object.defineProperty(globalThis, name, descriptor);
    else Reflect.deleteProperty(globalThis, name);
  }
});

test('warns only for changes after the last successful save or load', async () => {
  await click('Create game');
  expect(wouldWarn()).toBeFalsy();
  await click('Add Antelope');
  expect(wouldWarn()).toBeTruthy();
  await click('Save game');
  expect(wouldWarn()).toBeFalsy();
  expect(dom.window.document.body.textContent).toContain('Game saved.');
  await click('Step +1');
  expect(wouldWarn()).toBeTruthy();
  await click('Load');
  expect(wouldWarn()).toBeFalsy();
  expect(dom.window.document.querySelector('[data-testid="round"]')!.textContent).toBe('0');
  expect(dom.window.document.querySelector('[data-testid="animal-count"]')!.textContent).toBe('1');
});

test('failed saving retains the active game and its unsaved warning', async () => {
  await click('Create game'); await click('Add Antelope');
  saveFails = true;
  await click('Save game');
  expect(wouldWarn()).toBeTruthy();
  expect(dom.window.document.querySelector('[role="alert"]')).toBeTruthy();
  expect(dom.window.document.querySelector('[data-testid="animal-count"]')!.textContent).toBe('1');
  expect(dom.window.document.body.textContent).not.toContain('Game saved.');
});
