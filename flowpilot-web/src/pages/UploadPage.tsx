import { useRef, useState } from 'react';
import { uploadRecording } from '../api/client';

interface Props {
  onBack: () => void;
  onUploaded: () => void;
}

export function UploadPage({ onBack, onUploaded }: Props) {
  const fileRef = useRef<HTMLInputElement>(null);
  const [sellerEmail, setSellerEmail] = useState('');
  const [gdpr, setGdpr] = useState(false);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    const file = fileRef.current?.files?.[0];
    if (!file || !sellerEmail || !gdpr) return;

    setLoading(true);
    setError(null);
    setSuccess(null);

    try {
      const result = await uploadRecording(file, sellerEmail, gdpr);
      setSuccess(result.message);
      setTimeout(onUploaded, 2000);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Okänt fel');
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="page">
      <header className="page-header">
        <button className="btn btn-ghost" onClick={onBack}>← Tillbaka</button>
        <h1>Ladda upp samtalsinspelning</h1>
      </header>

      <div className="card" style={{ maxWidth: 560 }}>
        <form onSubmit={handleSubmit} className="form-stack">
          <div className="form-field">
            <label htmlFor="audioFile">Inspelning</label>
            <input
              id="audioFile"
              type="file"
              accept="audio/*,video/*"
              ref={fileRef}
              required
            />
            <span className="field-hint">
              Ljud- eller videofiler (MP3, M4A, WAV, MP4, WEBM m.m. – t.ex. Teams, Zoom eller Google Meet)
            </span>
          </div>

          <div className="form-field">
            <label htmlFor="sellerEmail">Din e-postadress</label>
            <input
              id="sellerEmail"
              type="email"
              placeholder="anna@foretaget.se"
              value={sellerEmail}
              onChange={e => setSellerEmail(e.target.value)}
              required
            />
            <span className="field-hint">
              Används för att matcha inspelningen mot rätt Pipedrive-deal.
            </span>
          </div>

          <div className="form-field form-field-checkbox">
            <input
              id="gdpr"
              type="checkbox"
              checked={gdpr}
              onChange={e => setGdpr(e.target.checked)}
              required
            />
            <label htmlFor="gdpr">
              Jag bekräftar att alla samtalsparter har informerats om att samtalet spelas in
              och behandlas av AI för sammanfattning (GDPR-samtycke).
            </label>
          </div>

          {error && <div className="alert alert-error">{error}</div>}
          {success && <div className="alert alert-success">{success}</div>}

          <button
            type="submit"
            className="btn btn-primary"
            disabled={loading}
          >
            {loading ? 'Laddar upp…' : 'Ladda upp och starta analys'}
          </button>
        </form>
      </div>
    </div>
  );
}
