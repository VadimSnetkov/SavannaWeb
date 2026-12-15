import { useEffect, useState } from 'react';
import App from './App';
import type { Session } from './models/account';
import { AuthForm } from './UI/AuthForm';
import { setAccessToken } from './service/http';

/// Summary:
/// Preserves the mounted game during reauthentication and clears it on intentional logout.
export default function Root() {
  const [session, setSession] = useState<Session | null>(null);
  const [player, setPlayer] = useState<string | null>(null);
  useEffect(() => {
    const expire = () => setSession(null);
    window.addEventListener('savanna-session-expired', expire);
    return () => window.removeEventListener('savanna-session-expired', expire);
  }, []);

  /// Summary:
  /// Supplies the access token and switches game state if a different account signs in.
  function authenticate(next: Session) {
    setAccessToken(next.accessToken); setPlayer(next.email); setSession(next);
  }

  /// Summary:
  /// Ends the local login after the app has discarded its active game.
  function signOut() { setAccessToken(null); setSession(null); setPlayer(null); }

  return <>
    {player && <App key={player} email={player} enabled={!!session} onSignOut={signOut} />}
    {!session && <AuthForm expired={!!player} onAuthenticated={authenticate} />}
  </>;
}
