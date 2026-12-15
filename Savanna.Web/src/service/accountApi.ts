import type { SavedGame, SaveResponse, Session } from '../models/account';
import type { Game } from '../models/game';
import { request } from './http';

export const accountApi = {
  /// Summary:
  /// Registers or signs in using the authentication service.
  authenticate: (action: 'login' | 'register', email: string, password: string) =>
    request<Session>(`/api/auth/${action}`, 'POST', { email, password }, false),
  /// Summary:
  /// Lists only the current user's saves.
  list: () => request<SavedGame[]>('/api/saves'),
  /// Summary:
  /// Requests the server to save a paused game without trusting browser state.
  save: (gameId: string, name: string) => request<SaveResponse>('/api/saves', 'POST', { gameId, name }),
  /// Summary:
  /// Restores an owned save as a new paused game.
  load: (id: string) => request<Game>(`/api/saves/${id}/load`, 'POST'),
  /// Summary:
  /// Deletes an owned save.
  remove: (id: string) => request<void>(`/api/saves/${id}`, 'DELETE'),
};
