import { useEffect, useState } from 'react';
import {
  approveDraft,
  getDraft,
  linkDeal,
  rejectDraft,
  sendEmail,
  updateDraft,
} from '../api/client';
import { AiBadge } from '../components/AiBadge';
import { ConfidenceBadge } from '../components/ConfidenceBadge';
import { DraftStatusBadge, FieldStatusBadge, MatchStatusBadge } from '../components/StatusBadge';
import type { DraftDetailDto } from '../types';

interface Props {
  draftId: string;
  onBack: () => void;
}

export function DraftDetailPage({ draftId, onBack }: Props) {
  const [draft, setDraft] = useState<DraftDetailDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Redigerbara fält
  const [crmNote, setCrmNote]     = useState('');
  const [emailDraft, setEmailDraft] = useState('');
  const [dirty, setDirty]         = useState(false);

  // Explicit bekräftelse av känsliga fält
  const [confirmedIds, setConfirmedIds] = useState<Set<string>>(new Set());

  // Länka deal manuellt
  const [dealId, setDealId]         = useState('');
  const [contactId, setContactId]   = useState('');

  // Mejl
  const [emailTo, setEmailTo]       = useState('');
  const [emailSubject, setEmailSubject] = useState('Uppföljning kundsamtal');

  const [actionLoading, setActionLoading] = useState(false);
  const [actionMsg, setActionMsg] = useState<{ type: 'ok' | 'err'; text: string } | null>(null);

  useEffect(() => {
    getDraft(draftId)
      .then(d => {
        setDraft(d);
        setCrmNote(d.crmNote);
        setEmailDraft(d.emailDraft ?? '');
      })
      .catch(err => setError(err instanceof Error ? err.message : 'Okänt fel'))
      .finally(() => setLoading(false));
  }, [draftId]);

  function handleCrmChange(v: string) { setCrmNote(v); setDirty(true); }
  function handleEmailChange(v: string) { setEmailDraft(v); setDirty(true); }

  function toggleConfirm(id: string) {
    setConfirmedIds(prev => {
      const next = new Set(prev);
      if (next.has(id)) next.delete(id); else next.add(id);
      return next;
    });
  }

  async function doAction(fn: () => Promise<void>, successMsg: string) {
    setActionLoading(true);
    setActionMsg(null);
    try {
      if (dirty) await updateDraft(draftId, { crmNote, emailDraft });
      await fn();
      setActionMsg({ type: 'ok', text: successMsg });
      setDirty(false);
      const updated = await getDraft(draftId);
      setDraft(updated);
      setCrmNote(updated.crmNote);
      setEmailDraft(updated.emailDraft ?? '');
    } catch (err) {
      setActionMsg({ type: 'err', text: err instanceof Error ? err.message : 'Fel' });
    } finally {
      setActionLoading(false);
    }
  }

  async function handleSave() {
    await doAction(() => Promise.resolve(), 'Ändringar sparade.');
  }

  async function handleApprove() {
    await doAction(
      () => approveDraft(draftId, { explicitlyConfirmedFieldIds: Array.from(confirmedIds) }),
      '✓ Utkastet är godkänt och CRM har uppdaterats.'
    );
  }

  async function handleReject() {
    if (!confirm('Avvisa utkastet? Det kommer inte att skrivas till Pipedrive.')) return;
    await doAction(() => rejectDraft(draftId), 'Utkastet avvisades.');
  }

  async function handleLinkDeal(e: React.FormEvent) {
    e.preventDefault();
    await doAction(
      () => linkDeal(draftId, { pipedriveDealId: dealId, pipedriveContactId: contactId }),
      'Deal kopplad.'
    );
  }

  async function handleSendEmail(e: React.FormEvent) {
    e.preventDefault();
    await doAction(
      () => sendEmail(draftId, { toAddress: emailTo, subject: emailSubject }),
      'Mejl skickat.'
    );
  }

  if (loading) return <div className="spinner-wrap"><div className="spinner" /></div>;
  if (error)   return <div className="page"><div className="alert alert-error">{error}</div></div>;
  if (!draft)  return null;

  const isPending  = draft.status === 'PendingApproval';
  const needsLink  = draft.matchStatus !== 'Matched';

  const requiresConfirm = draft.fieldSuggestions.filter(
    fs => fs.status === 'RequiresExplicitConfirmation'
  );
  const needsVerify = draft.fieldSuggestions.filter(
    fs => fs.status === 'NeedsVerification'
  );
  const normal = draft.fieldSuggestions.filter(
    fs => fs.status === 'Proposed' || fs.status === 'Accepted' || fs.status === 'Rejected'
  );

  return (
    <div className="page">
      <header className="page-header">
        <button className="btn btn-ghost" onClick={onBack}>← Tillbaka</button>
        <div className="page-header-meta">
          <DraftStatusBadge status={draft.status} />
          <MatchStatusBadge status={draft.matchStatus} />
          <span className="draft-date">
            {new Date(draft.createdAt).toLocaleString('sv-SE', { dateStyle: 'medium', timeStyle: 'short' })}
          </span>
        </div>
      </header>

      {actionMsg && (
        <div className={`alert ${actionMsg.type === 'ok' ? 'alert-success' : 'alert-error'}`}>
          {actionMsg.text}
        </div>
      )}

      {/* ── Länka deal manuellt ── */}
      {needsLink && isPending && (
        <div className="card card-warning">
          <h3>⚠ Ingen deal matchad automatiskt</h3>
          <p>
            {draft.matchStatus === 'MultipleDeals'
              ? 'Flera öppna deals hittades för säljaren. Välj rätt deal manuellt.'
              : 'Ingen deal hittades. Koppla rätt deal för att kunna godkänna utkastet.'}
          </p>
          <form onSubmit={handleLinkDeal} className="form-inline">
            <input
              type="text"
              placeholder="Pipedrive Deal-ID"
              value={dealId}
              onChange={e => setDealId(e.target.value)}
              required
            />
            <input
              type="text"
              placeholder="Pipedrive Kontakt-ID"
              value={contactId}
              onChange={e => setContactId(e.target.value)}
              required
            />
            <button type="submit" className="btn btn-secondary" disabled={actionLoading}>
              Koppla deal
            </button>
          </form>
        </div>
      )}

      {/* ── Fältförslag ── */}
      {draft.fieldSuggestions.length > 0 && (
        <section className="card">
          <div className="card-header">
            <h2>Fältförslag till Pipedrive</h2>
            <AiBadge />
          </div>
          <p className="card-hint">
            Granska varje förslag. Fält markerade med ⚠ kräver extra uppmärksamhet
            och/eller explicit bekräftelse.
          </p>

          <table className="field-table">
            <thead>
              <tr>
                <th>Fält</th>
                <th>Nuvarande</th>
                <th>Föreslaget</th>
                <th>Konfidens</th>
                <th>Status</th>
                {requiresConfirm.length > 0 && <th>Bekräfta</th>}
              </tr>
            </thead>
            <tbody>
              {[...requiresConfirm, ...needsVerify, ...normal].map(fs => (
                <tr key={fs.id} className={fs.status === 'NeedsVerification' ? 'row-warning' : ''}>
                  <td><code>{fs.fieldKey}</code></td>
                  <td className="value-cell">{fs.currentValue ?? <em>–</em>}</td>
                  <td className="value-cell proposed">{fs.proposedValue}</td>
                  <td><ConfidenceBadge score={fs.confidenceScore} /></td>
                  <td><FieldStatusBadge status={fs.status} /></td>
                  {requiresConfirm.length > 0 && (
                    <td>
                      {fs.status === 'RequiresExplicitConfirmation' ? (
                        <label className="checkbox-label">
                          <input
                            type="checkbox"
                            checked={confirmedIds.has(fs.id)}
                            onChange={() => toggleConfirm(fs.id)}
                            disabled={!isPending}
                          />
                          Ja, bekräfta
                        </label>
                      ) : <span>–</span>}
                    </td>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
        </section>
      )}

      {/* ── CRM-anteckning ── */}
      <section className="card">
        <div className="card-header">
          <h2>CRM-anteckning</h2>
          <AiBadge />
        </div>
        <textarea
          className="textarea"
          rows={6}
          value={crmNote}
          onChange={e => handleCrmChange(e.target.value)}
          disabled={!isPending}
          placeholder="AI-genererad sammanfattning av samtalet…"
        />
        {dirty && <span className="unsaved-hint">Osparade ändringar</span>}
      </section>

      {/* ── Mejlutkast ── */}
      <section className="card">
        <div className="card-header">
          <h2>Mejlutkast</h2>
          <AiBadge />
        </div>
        <textarea
          className="textarea"
          rows={7}
          value={emailDraft}
          onChange={e => handleEmailChange(e.target.value)}
          disabled={!isPending}
          placeholder="AI-genererat uppföljningsmejl…"
        />

        {!isPending && draft.status === 'Approved' && (
          <form onSubmit={handleSendEmail} className="send-email-form">
            <h3>Skicka mejl</h3>
            <div className="form-inline">
              <input
                type="email"
                placeholder="Till (e-post)"
                value={emailTo}
                onChange={e => setEmailTo(e.target.value)}
                required
              />
              <input
                type="text"
                placeholder="Ämne"
                value={emailSubject}
                onChange={e => setEmailSubject(e.target.value)}
                required
              />
              <button type="submit" className="btn btn-secondary" disabled={actionLoading}>
                Skicka
              </button>
            </div>
          </form>
        )}
      </section>

      {/* ── Åtgärdsknappar ── */}
      {isPending && (
        <div className="action-bar">
          {dirty && (
            <button className="btn btn-ghost" onClick={handleSave} disabled={actionLoading}>
              Spara utkast
            </button>
          )}
          <button
            className="btn btn-danger"
            onClick={handleReject}
            disabled={actionLoading}
          >
            Avvisa
          </button>
          <button
            className="btn btn-primary"
            onClick={handleApprove}
            disabled={actionLoading || needsLink}
            title={needsLink ? 'Koppla en deal innan du kan godkänna' : undefined}
          >
            {actionLoading ? 'Arbetar…' : '✓ Godkänn och skriv till Pipedrive'}
          </button>
        </div>
      )}
    </div>
  );
}
