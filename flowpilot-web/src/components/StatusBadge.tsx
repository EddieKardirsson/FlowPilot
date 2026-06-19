import type { DraftStatus, FieldSuggestionStatus, MatchStatus } from '../types';

interface DraftStatusProps { status: DraftStatus }
interface MatchStatusProps { status: MatchStatus }
interface FieldStatusProps { status: FieldSuggestionStatus }

export function DraftStatusBadge({ status }: DraftStatusProps) {
  const map: Record<DraftStatus, { label: string; cls: string }> = {
    PendingApproval: { label: 'Väntar granskning', cls: 'badge-warning' },
    Approved:        { label: 'Godkänt',           cls: 'badge-success' },
    Rejected:        { label: 'Avvisat',            cls: 'badge-danger'  },
  };
  const { label, cls } = map[status];
  return <span className={`badge ${cls}`}>{label}</span>;
}

export function MatchStatusBadge({ status }: MatchStatusProps) {
  const map: Record<MatchStatus, { label: string; cls: string }> = {
    Matched:       { label: '✓ Matchad deal',      cls: 'badge-success' },
    Unmatched:     { label: '⚠ Ingen deal hittad', cls: 'badge-danger'  },
    MultipleDeals: { label: '⚠ Välj affär',           cls: 'badge-warning' },
  };
  const { label, cls } = map[status];
  return <span className={`badge ${cls}`}>{label}</span>;
}

export function FieldStatusBadge({ status }: FieldStatusProps) {
  const map: Record<FieldSuggestionStatus, { label: string; cls: string }> = {
    Proposed:                     { label: 'Föreslaget',           cls: 'badge-info'    },
    Accepted:                     { label: 'Godkänt',              cls: 'badge-success' },
    Rejected:                     { label: 'Avvisat',              cls: 'badge-danger'  },
    NeedsVerification:            { label: '⚠ Behöver verifieras', cls: 'badge-warning' },
    RequiresExplicitConfirmation: { label: '⚠ Kräver bekräftelse', cls: 'badge-orange'  },
  };
  const { label, cls } = map[status];
  return <span className={`badge ${cls}`}>{label}</span>;
}
