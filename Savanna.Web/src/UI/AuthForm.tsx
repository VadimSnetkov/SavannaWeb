import { useState } from 'react';
import type { FormEvent } from 'react';
import type { Session } from '../models/account';
import { accountApi } from '../service/accountApi';

/// Summary:
/// Provides registration and login without storing credentials in browser storage.
export function AuthForm({ onAuthenticated, expired }: { onAuthenticated: (session: Session) => void; expired: boolean }) {
  const [action, setAction] = useState<'login' | 'register'>('login');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  /// Summary:
  /// Submits credentials once and clears the password after success.
  async function submit(event: FormEvent) {
    event.preventDefault();
    if (busy) return;
    setBusy(true); setError('');
    try {
      const session = await accountApi.authenticate(action, email.trim(), password);
      setPassword(''); onAuthenticated(session);
    } catch (failure) { setError(failure instanceof Error ? failure.message : 'Sign-in failed.'); }
    finally { setBusy(false); }
  }

  return <div className="auth-overlay"><section className="panel auth-panel" aria-label="Account">
    <span className="brand-mark" aria-hidden="true">s.</span><p className="eyebrow">SAVANNA WEB</p>
    <h1>{action === 'login' ? 'Welcome back.' : 'Your world starts here.'}</h1>
    <p>{expired ? 'Your session expired. Sign in with the same account to continue your active game.' : 'Sign in to create your savanna and keep your saved games.'}</p>
    <form onSubmit={event => void submit(event)}>
      <label>Email<input type="email" autoComplete="username" maxLength={256} required value={email} onChange={e => setEmail(e.target.value)} /></label>
      <label>Password<input type="password" autoComplete={action === 'register' ? 'new-password' : 'current-password'}
        maxLength={128} required value={password} onChange={e => setPassword(e.target.value)} /></label>
      {action === 'register' && <p className="muted">At least 10 characters, including uppercase, lowercase, a number and a symbol.</p>}
      {error && <div className="error" role="alert">{error}</div>}
      <button className="button primary" disabled={busy}>{busy ? 'Please wait…' : action === 'login' ? 'Sign in' : 'Create account'}</button>
    </form>
    <button className="button secondary" disabled={busy} onClick={() => { setAction(action === 'login' ? 'register' : 'login'); setError(''); }}>
      {action === 'login' ? 'Register instead' : 'Back to sign in'}
    </button>
  </section></div>;
}
