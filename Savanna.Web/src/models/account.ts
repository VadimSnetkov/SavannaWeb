export interface Session {
  accessToken: string;
  expiresAt: string;
  email: string;
}

export interface SavedGame {
  id: string;
  name: string;
  round: number;
  animalCounts: Record<string, number>;
  savedAt: string;
}

export interface SaveResponse {
  save: SavedGame;
  revision: number;
}
