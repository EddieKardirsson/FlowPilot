import { useEffect, useState } from 'react';
import { getDrafts } from '../api/client';
import { DraftStatusBadge, MatchStatusBadge } from '../components/StatusBadge';
import type { DraftSummaryDto } from '../types';

interface Props {
  onSelect: (id: string) => void;
  onUpload: () => void;
}

export function DraftListPage({ onSelect, onUpload }: Props) {
  const [drafts, setDrafts] = useState<DraftSummaryDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    getDrafts()
      .then(setDrafts)
      .catch(err => setError(err instanceof Error ? err.message : 'Okänt fel'))
      .finally(() => setLoading(false));
  }, []);

  const pending = drafts.filter(d => d.status === 'PendingApproval');
  const done    = drafts.filter(d => d.status !== 'PendingApproval');

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>Mina utkast</h1>
          <p className="page-sub">Gå igenom AI-genererade utkast och godkänn eller avvisa dem.</p>
        </div>
        <button className="btn btn-primary" onClick={onUpload}>
          + Ladda upp inspelning
        </button>
      </header>

      {loading && <div className="spinner-wrap"><div className="spinner" /></div>}
      {error && <div className="alert alert-error">{error}</div>}

      {!loading && !error && (
        <>
          {pending.length === 0 && done.length === 0 && (
            <div className="empty-state">
              <span className="empty-icon">📭</span>
              <p>Inga utkast ännu. Ladda upp en inspelning för att komma igång.</p>
            </div>
          )}

          {pending.length > 0 && (
            <section>
              <h2 className="section-title">Väntar på granskning ({pending.length})</h2>
              <div className="draft-list">
                {pending.map(d => (
                  <DraftCard key={d.id} draft={d} onSelect={onSelect} />
                ))}
              </div>
            </section>
          )}

          {done.length > 0 && (
            <section style={{ marginTop: '2rem' }}>
              <h2 className="section-title">Hanterade</h2>
              <div className="draft-list">
                {done.map(d => (
                  <DraftCard key={d.id} draft={d} onSelect={onSelect} />
                ))}
              </div>
            </section>
          )}
        </>
      )}
    </div>
  );
}

function DraftCard({ draft, onSelect }: { draft: DraftSummaryDto; onSelect: (id: string) => void }) {
  const date = new Date(draft.createdAt).toLocaleString('sv-SE', {
    dateStyle: 'short', timeStyle: 'short',
  });

  return (
    <button className="draft-card" onClick={() => onSelect(draft.id)}>
      <div className="draft-card-top">
        <div className="draft-card-meta">
          <span className="draft-date">{date}</span>
          <DraftStatusBadge status={draft.status} />
          <MatchStatusBadge status={draft.matchStatus} />
        </div>
        <span className="chevron">›</span>
      </div>
      <div className="draft-card-bottom">
        {draft.pipedriveDealId && (
          <span className="draft-detail">Deal: {draft.pipedriveDealId}</span>
        )}
        {draft.pendingFieldSuggestions > 0 && (
          <span className="draft-detail badge badge-info">
            {draft.pendingFieldSuggestions} fältförslag
          </span>
        )}
      </div>
    </button>
  );
}
