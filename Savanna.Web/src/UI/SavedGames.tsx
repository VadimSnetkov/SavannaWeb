import { useState } from 'react';
import type { SavedGame } from '../models/account';

/// Summary:
/// Shows save metadata and explicit save, load and delete controls.
export function SavedGames({ saves, busy, canSave, dirty, onSave, onLoad, onDelete, onRefresh }: {
  saves: SavedGame[]; busy: boolean; canSave: boolean; dirty: boolean;
  onSave: (name: string) => void; onLoad: (id: string) => void;
  onDelete: (id: string) => void; onRefresh: () => void;
}) {
  const [name, setName] = useState('My savanna');
  return <section className="panel saves-panel" aria-label="Saved games">
    <p className="eyebrow">PICK UP WHERE YOU LEFT OFF</p><h2>Saved games</h2>
    <form onSubmit={event => { event.preventDefault(); if (canSave && name.trim()) onSave(name.trim()); }}>
      <label>Save name<input value={name} onChange={e => setName(e.target.value)} maxLength={80} required /></label>
      <button className="button primary" disabled={busy || !canSave || !name.trim()}>Save game</button>
    </form>
    <p className="muted">{canSave ? dirty ? 'You have unsaved changes.' : 'No unsaved changes.' : 'Pause your game to save it.'} Each save creates a new entry.</p>
    <button className="button secondary" disabled={busy} onClick={onRefresh}>Refresh saves</button>
    {saves.length === 0 && <p className="muted">No saved games yet.</p>}
    <ul className="save-list">{saves.map(save => <li key={save.id}>
      <strong>{save.name}</strong><span>Round {save.round} · {Object.values(save.animalCounts).reduce((a, b) => a + b, 0)} living animals</span>
      <span>{Object.entries(save.animalCounts).map(([species, count]) => `${species}: ${count}`).join(' · ')}</span>
      <small>{new Date(save.savedAt).toLocaleString()}</small>
      <div className="save-actions"><button className="button secondary" disabled={busy} onClick={() => onLoad(save.id)}>Load</button>
        <button className="button secondary" disabled={busy} onClick={() => { if (window.confirm(`Delete save “${save.name}”?`)) onDelete(save.id); }}>Delete</button></div>
    </li>)}</ul>
  </section>;
}
