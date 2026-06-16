// ── Enums (matchar FlowPilot.Core/Domain/Enums) ────────────────────────────

export type DraftStatus =
  | 'PendingApproval'
  | 'Approved'
  | 'Rejected';

export type MatchStatus =
  | 'Unmatched'
  | 'Matched'
  | 'MultipleDeals';

export type FieldSuggestionStatus =
  | 'Proposed'
  | 'Accepted'
  | 'Rejected'
  | 'NeedsVerification'
  | 'RequiresExplicitConfirmation';

// ── API-responses (matchar FlowPilot.Api/DTOs) ──────────────────────────────

export interface FieldSuggestionDto {
  id: string;
  fieldKey: string;
  proposedValue: string;
  currentValue: string | null;
  confidenceScore: number;
  status: FieldSuggestionStatus;
}

export interface DraftSummaryDto {
  id: string;
  recordingId: string;
  status: DraftStatus;
  matchStatus: MatchStatus;
  pipedriveDealId: string | null;
  pendingFieldSuggestions: number;
  createdAt: string;
}

export interface DraftDetailDto {
  id: string;
  recordingId: string;
  status: DraftStatus;
  matchStatus: MatchStatus;
  pipedriveContactId: string | null;
  pipedriveDealId: string | null;
  crmNote: string;
  emailDraft: string | null;
  fieldSuggestions: FieldSuggestionDto[];
  createdAt: string;
}

// ── Request-typer (matchar FlowPilot.Api/DTOs) ──────────────────────────────

export interface ApproveDraftRequest {
  explicitlyConfirmedFieldIds: string[];
}

export interface UpdateDraftRequest {
  crmNote?: string;
  emailDraft?: string;
}

export interface LinkDealRequest {
  pipedriveDealId: string;
  pipedriveContactId: string;
}

export interface SendEmailRequest {
  toAddress: string;
  subject: string;
}

// ── Intern navigationsstate ─────────────────────────────────────────────────

export type AppView =
  | { page: 'login' }
  | { page: 'upload' }
  | { page: 'list' }
  | { page: 'detail'; draftId: string };
