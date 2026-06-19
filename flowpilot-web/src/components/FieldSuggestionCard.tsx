import { FieldStatusBadge } from './StatusBadge';
import type { FieldSuggestionDto } from '../types';
import {
  duplicateIndex,
  formatFieldValue,
  getConfidenceLabel,
  getFieldAttentionReason,
  getFieldLabel,
} from '../utils/fieldSuggestions';

interface Props {
  suggestion: FieldSuggestionDto;
  allSuggestions: FieldSuggestionDto[];
  isPending: boolean;
  confirmedIds: Set<string>;
  onToggleConfirm: (id: string) => void;
}

export function FieldSuggestionCard({
  suggestion: fs,
  allSuggestions,
  isPending,
  confirmedIds,
  onToggleConfirm,
}: Props) {
  const label = getFieldLabel(fs.fieldKey);
  const dup = duplicateIndex(fs, allSuggestions);
  const reason = getFieldAttentionReason(fs);
  const confidence = getConfidenceLabel(fs.confidenceScore);
  const needsConfirm = fs.status === 'RequiresExplicitConfirmation';

  return (
    <article
      className={`field-suggestion-card ${
        fs.status === 'NeedsVerification' ? 'field-suggestion-card--warning' : ''
      } ${needsConfirm ? 'field-suggestion-card--confirm' : ''}`}
    >
      <header className="field-suggestion-card__header">
        <div>
          <h3 className="field-suggestion-card__title">
            {label}
            {dup && (
              <span className="field-suggestion-card__alt">
                Alternativ {dup.index} av {dup.total}
              </span>
            )}
          </h3>
        </div>
        <div className="field-suggestion-card__meta">
          <span
            className={`confidence-badge confidence-${confidence.cls}`}
            title={`Konfidens: ${Math.round(fs.confidenceScore * 100)} %`}
          >
            {confidence.text}
          </span>
          <FieldStatusBadge status={fs.status} />
        </div>
      </header>

      <dl className="field-suggestion-card__values">
        <div className="field-suggestion-card__row">
          <dt>Nuvarande i Pipedrive</dt>
          <dd>
            {fs.currentValue
              ? formatFieldValue(fs.fieldKey, fs.currentValue)
              : <em className="text-muted">Inget värde</em>}
          </dd>
        </div>
        <div className="field-suggestion-card__row field-suggestion-card__row--proposed">
          <dt>AI föreslår</dt>
          <dd>{formatFieldValue(fs.fieldKey, fs.proposedValue)}</dd>
        </div>
      </dl>

      {reason && (
        <p className="field-suggestion-card__reason">{reason}</p>
      )}

      {needsConfirm && isPending && (
        <label className="field-suggestion-card__confirm checkbox-label">
          <input
            type="checkbox"
            checked={confirmedIds.has(fs.id)}
            onChange={() => onToggleConfirm(fs.id)}
          />
          Ja, uppdatera detta i Pipedrive
        </label>
      )}
    </article>
  );
}
