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
import { FieldSuggestionCard } from '../components/FieldSuggestionCard';
import { DraftStatusBadge, MatchStatusBadge } from '../components/StatusBadge';
import type { DraftDetailDto } from '../types';
import { formatDealValue, formatStageId, hasDuplicateFieldKeys } from '../utils/fieldSuggestions';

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
  const [selectedDealId, setSelectedDealId] = useState('');
  const [manualDealId, setManualDealId]     = useState('');
  const [manualContactId, setManualContactId] = useState('');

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
    const contactId =
      draft?.pipedriveContactId ?? draft?.matchContact?.id ?? manualContactId;
    const pipedriveDealId = selectedDealId || manualDealId;
    if (!pipedriveDealId || !contactId) return;

    await doAction(
      () => linkDeal(draftId, { pipedriveDealId, pipedriveContactId: contactId }),
      'Affären är kopplad.'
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

      {/* ── Välj / koppla affär ── */}
      {needsLink && isPending && (
        <div className="card card-warning">
          <h3>
            {draft.matchStatus === 'MultipleDeals'
              ? '⚠ Vilken affär gäller samtalet?'
              : '⚠ Ingen affär matchad automatiskt'}
          </h3>
          <p>
            {draft.matchStatus === 'MultipleDeals'
              ? 'Flera öppna affärer hittades i Pipedrive. Välj den som samtalet handlade om.'
              : 'Ingen passande affär hittades. Koppla rätt affär för att kunna godkänna utkastet.'}
          </p>

          {draft.matchContact && (
            <p className="deal-picker-contact">
              Kontakt: <strong>{draft.matchContact.name}</strong>
              {draft.matchContact.email && (
                <span className="deal-picker-contact-email"> ({draft.matchContact.email})</span>
              )}
            </p>
          )}

          <form onSubmit={handleLinkDeal} className="deal-picker-form">
            {draft.candidateDeals.length > 0 ? (
              <fieldset className="deal-picker-list">
                <legend className="sr-only">Välj affär</legend>
                {draft.candidateDeals.map(deal => (
                  <label key={deal.id} className="deal-picker-option">
                    <input
                      type="radio"
                      name="selectedDeal"
                      value={deal.id}
                      checked={selectedDealId === deal.id}
                      onChange={() => setSelectedDealId(deal.id)}
                      required={draft.candidateDeals.length > 0}
                    />
                    <span className="deal-picker-option-body">
                      <span className="deal-picker-option-title">{deal.title}</span>
                      <span className="deal-picker-option-meta">
                        {formatDealValue(deal.value)} · {formatStageId(deal.stageId)}
                      </span>
                    </span>
                  </label>
                ))}
              </fieldset>
            ) : (
              <div className="form-inline">
                <input
                  type="text"
                  placeholder="Pipedrive Deal-ID"
                  value={manualDealId}
                  onChange={e => setManualDealId(e.target.value)}
                  required
                />
                <input
                  type="text"
                  placeholder="Pipedrive Kontakt-ID"
                  value={manualContactId}
                  onChange={e => setManualContactId(e.target.value)}
                  required
                />
              </div>
            )}

            <button
              type="submit"
              className="btn btn-secondary"
              disabled={actionLoading || (draft.candidateDeals.length > 0 && !selectedDealId)}
            >
              Koppla vald affär
            </button>
          </form>
        </div>
      )}

      {/* ── Fältförslag ── */}
      {draft.fieldSuggestions.length > 0 && (
        <section className="card">
          <div className="card-header">
            <h2>Föreslagna uppdateringar i Pipedrive</h2>
            <AiBadge />
          </div>
          <p className="card-hint">
            AI föreslår att dessa uppgifter uppdateras efter samtalet. Granska varje
            punkt och kryssa i de som stämmer innan du godkänner hela utkastet.
          </p>

          {hasDuplicateFieldKeys(draft.fieldSuggestions) && (
            <div className="alert alert-warning-inline">
              AI hittade flera möjliga värden för samma fält. Välj vilket alternativ
              som stämmer – du behöver bara godkänna ett värde per fält.
            </div>
          )}

          <div className="field-suggestion-list">
            {[...requiresConfirm, ...needsVerify, ...normal].map(fs => (
              <FieldSuggestionCard
                key={fs.id}
                suggestion={fs}
                allSuggestions={draft.fieldSuggestions}
                isPending={isPending}
                confirmedIds={confirmedIds}
                onToggleConfirm={toggleConfirm}
              />
            ))}
          </div>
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
            title={needsLink ? 'Koppla en affär innan du kan godkänna' : undefined}
          >
            {actionLoading ? 'Arbetar…' : '✓ Godkänn och skriv till Pipedrive'}
          </button>
        </div>
      )}
    </div>
  );
}
