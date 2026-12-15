import type { Game, GameCommand } from '../models/game';
import { request as apiRequest } from './http';

/// Summary:
/// Routes simulation commands through the shared authenticated HTTP client.
const request = <T>(path: string, method = 'GET', body?: unknown) => apiRequest<T>(`/api/games${path}`, method, body);

export const gameApi = {
  /// Summary:
  /// Creates an empty game on the server.
  create: () => request<Game>('', 'POST'),
  /// Summary:
  /// Reads a fresh snapshot without advancing the simulation.
  get: (id: string) => request<Game>(`/${id}`),
  /// Summary:
  /// Sends a play, pause or single-round command.
  command: (id: string, command: GameCommand) => request<Game>(`/${id}/${command}`, 'POST'),
  /// Summary:
  /// Adds an animal of an available species.
  spawn: (id: string, species: string) => request<Game>(`/${id}/animals`, 'POST', { species }),
  /// Summary:
  /// Releases a game and discards its progress.
  end: (id: string) => request<void>(`/${id}`, 'DELETE'),
};
