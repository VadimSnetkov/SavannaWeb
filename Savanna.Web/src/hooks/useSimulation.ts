import { useCallback, useEffect, useRef, useState } from 'react';
import type { Game, GameCommand } from '../models/game';
import { gameApi } from '../service/gameApi';
import { accountApi } from '../service/accountApi';
import type { SavedGame } from '../models/account';
import { ApiError } from '../models/ApiError';
import { HttpStatus } from '../models/HttpStatus';

/// Summary:
/// Coordinates commands and polling so older responses cannot overwrite newer state.
export function useSimulation(enabled: boolean) {
  const [saves, setSaves] = useState<SavedGame[]>([]);
  const [savedRevision, setSavedRevision] = useState(0);
  const [notice, setNotice] = useState('');
  const [game, setGame] = useState<Game | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const gameRef = useRef<Game | null>(null);
  const busyRef = useRef(false);
  const queue = useRef<Promise<unknown>>(Promise.resolve());

  /// Summary:
  /// Updates the state and the latest-game reference together.
  const accept = useCallback((next: Game | null) => {
    gameRef.current = next;
    setGame(next);
  }, []);

  /// Summary:
  /// Runs requests in order, including requests made by the refresh timer.
  const enqueue = useCallback((operation: () => Promise<void>) => {
    const pending = queue.current.then(operation);
    queue.current = pending.catch(() => undefined);
    return pending;
  }, []);

  /// Summary:
  /// Shows connection errors and lets the user replace expired games.
  const reportError = useCallback((failure: unknown) => {
    setError(failure instanceof Error ? failure.message : 'Something went wrong. Try again.');
  }, []);

  /// Summary:
  /// Prevents duplicate commands while a previous button action is pending.
  const perform = useCallback(async (operation: () => Promise<void>) => {
    if (busyRef.current || !enabled) return;
    busyRef.current = true;
    setBusy(true);
    setError(''); setNotice('');
    try { await enqueue(operation); }
    catch (failure) { reportError(failure); }
    finally {
      busyRef.current = false;
      setBusy(false);
    }
  }, [enqueue, reportError, enabled]);

  /// Summary:
  /// Discards the previous game before creating a fresh, paused field.
  const newGame = useCallback(() => perform(async () => {
    if (gameRef.current) await gameApi.end(gameRef.current.id);
    accept(null);
    accept(await gameApi.create());
    setSavedRevision(0);
  }), [perform, accept]);

  /// Summary:
  /// Adds one animal without changing whether the game is running.
  const spawn = useCallback((species: string) => perform(async () => {
    if (gameRef.current) accept(await gameApi.spawn(gameRef.current.id, species));
  }), [perform, accept]);

  /// Summary:
  /// Controls the server clock or advances exactly one paused round.
  const command = useCallback((action: GameCommand) => perform(async () => {
    if (gameRef.current) accept(await gameApi.command(gameRef.current.id, action));
  }), [perform, accept]);

  /// Summary:
  /// Persists an exact paused revision and refreshes the owned save list.
  const save = useCallback((name: string) => perform(async () => {
    if (!gameRef.current) return;
    const response = await accountApi.save(gameRef.current.id, name);
    setSavedRevision(response.revision);
    setSaves(previous => [response.save, ...previous]);
    setNotice('Game saved.');
  }), [perform]);

  /// Summary:
  /// Loads first so a failed load cannot destroy the current game.
  const load = useCallback((id: string) => perform(async () => {
    const previous = gameRef.current;
    const restored = await accountApi.load(id);
    accept(restored); setSavedRevision(restored.revision);
    setNotice('Saved game loaded and paused.');
    if (previous) {
      try { await gameApi.end(previous.id); }
      catch { setNotice('Loaded successfully. The previous session will expire automatically.'); }
    }
  }), [perform, accept]);

  /// Summary:
  /// Deletes a save without touching the active game.
  const removeSave = useCallback((id: string) => perform(async () => {
    await accountApi.remove(id);
    setSaves(previous => previous.filter(save => save.id !== id));
  }), [perform]);

  /// Summary:
  /// Allows a failed save-list request to be retried independently.
  const refreshSaves = useCallback(() => perform(async () => setSaves(await accountApi.list())), [perform]);

  /// Summary:
  /// Discards the current session before completing an explicit logout.
  const signOut = useCallback((complete: () => void) => perform(async () => {
    if (gameRef.current) await gameApi.end(gameRef.current.id);
    accept(null); complete();
  }), [perform, accept]);

  useEffect(() => {
    if (!enabled) return;
    let active = true;
    void enqueue(async () => {
      try { const list = await accountApi.list(); if (active) setSaves(list); }
      catch (failure) { if (active) reportError(failure); }
    });
    return () => { active = false; };
  }, [enabled, enqueue, reportError]);

  const gameId = game?.id;
  const refreshMilliseconds = game?.roundDelayMilliseconds;
  useEffect(() => {
    if (!enabled || !gameId || !refreshMilliseconds) return;
    let active = true;
    let pending = false;
    const timer = window.setInterval(() => {
      if (pending || busyRef.current) return;
      pending = true;
      void enqueue(async () => {
        if (!active || gameRef.current?.id !== gameId) return;
        try {
          const next = await gameApi.get(gameId);
          if (active && gameRef.current?.id === gameId) accept(next);
        } catch (failure) {
          if (active) {
            if (failure instanceof ApiError && failure.status === HttpStatus.NotFound) accept(null);
            reportError(failure);
          }
        }
      }).finally(() => { pending = false; });
    }, refreshMilliseconds);
    return () => {
      active = false;
      window.clearInterval(timer);
    };
  }, [enabled, gameId, refreshMilliseconds, enqueue, accept, reportError]);

  const hasProgress = !!game && (game.revision !== savedRevision || game.isRunning);
  useEffect(() => {
    if (!hasProgress) return;
    /// Summary:
    /// Requests the browser's standard warning before unsaved progress is lost.
    const warnBeforeLeaving = (event: BeforeUnloadEvent) => {
      event.preventDefault();
      event.returnValue = '';
    };
    window.addEventListener('beforeunload', warnBeforeLeaving);
    return () => window.removeEventListener('beforeunload', warnBeforeLeaving);
  }, [hasProgress]);

  return { game, busy: busy || !enabled, error, notice, hasProgress, newGame, spawn, command, saves, save, load, removeSave, refreshSaves, signOut };
}
