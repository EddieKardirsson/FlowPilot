import { useState } from 'react';
import { setSellerId } from '../api/client';

interface Props {
  onLogin: () => void;
}

export function LoginPage({ onLogin }: Props) {
  const [id, setId] = useState('');

  function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    if (!id.trim()) return;
    setSellerId(id.trim());
    onLogin();
  }

  return (
    <div className="login-wrapper">
      <div className="login-card">
        <div className="login-logo">🎯 FlowPilot</div>
        <h1>Logga in</h1>
        <p className="login-sub">
          MVP-stub: ange ditt säljar-ID (används som{' '}
          <code>X-Seller-Id</code>-header mot API:t)
        </p>
        <form onSubmit={handleSubmit}>
          <label htmlFor="sellerId">Säljar-ID</label>
          <input
            id="sellerId"
            type="text"
            placeholder="t.ex. anna.svensson"
            value={id}
            onChange={e => setId(e.target.value)}
            autoFocus
          />
          <button type="submit" className="btn btn-primary btn-full" disabled={!id.trim()}>
            Fortsätt
          </button>
        </form>
      </div>
    </div>
  );
}
