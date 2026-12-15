import { ApiError } from '../models/ApiError';
import { apiErrorMessage } from './apiErrorMessage';

let accessToken: string | null = null;
const requestTimeoutMilliseconds = 15_000;

/// Summary:
/// Keeps the access token in memory, never in URLs or browser storage.
export function setAccessToken(token: string | null) { accessToken = token; }

/// Summary:
/// Calls an API with the current token and translates failures into readable messages.
export async function request<T>(path: string, method = 'GET', body?: unknown, authenticated = true): Promise<T> {
  const headers = new Headers();
  if (body !== undefined) headers.set('Content-Type', 'application/json');
  if (authenticated && accessToken) headers.set('Authorization', `Bearer ${accessToken}`);
  let response: Response;
  try {
    response = await fetch(path, {
      method, headers, body: body !== undefined ? JSON.stringify(body) : undefined,
      signal: AbortSignal.timeout(requestTimeoutMilliseconds),
    });
  } catch {
    throw new Error('Cannot reach Savanna. Check that the services are running.');
  }
  if (!response.ok) {
    const problem = await response.json().catch(() => ({}));
    if (response.status === 401 && authenticated) {
      accessToken = null;
      window.dispatchEvent(new Event('savanna-session-expired'));
    }
    const message = response.status === 401 && !authenticated
      ? 'Email or password is incorrect, or the account is temporarily locked.'
      : apiErrorMessage(response.status, problem);
    throw new ApiError(message, response.status);
  }
  return response.status === 204 ? undefined as T : response.json() as Promise<T>;
}
