import type {
  ApproveDraftRequest,
  DraftDetailDto,
  DraftSummaryDto,
  LinkDealRequest,
  SendEmailRequest,
  UpdateDraftRequest,
} from '../types';

// Vite proxy vidarebefordrar /api → http://localhost:5000 i dev (se vite.config.ts)
const BASE = '/api';

let currentSellerId = '';

export function setSellerId(id: string) {
  currentSellerId = id;
}

export function getSellerId(): string {
  return currentSellerId;
}

// ── Intern hjälpfunktion ────────────────────────────────────────────────────

async function request<T>(
  path: string,
  options: RequestInit = {}
): Promise<T> {
  const headers: Record<string, string> = {
    'X-Seller-Id': currentSellerId,
    ...(options.headers as Record<string, string>),
  };

  if (options.body && typeof options.body === 'string') {
    headers['Content-Type'] = 'application/json';
  }

  const res = await fetch(`${BASE}${path}`, { ...options, headers });

  if (!res.ok) {
    const err = await res.json().catch(() => ({ error: res.statusText }));
    throw new Error(err.error ?? `HTTP ${res.status}`);
  }

  if (res.status === 204) return undefined as T;
  return res.json() as Promise<T>;
}

// ── Recordings ──────────────────────────────────────────────────────────────

export async function uploadRecording(
  file: File,
  sellerEmail: string,
  gdprConsentConfirmed: boolean
): Promise<{ recordingId: string; status: string; message: string }> {
  const form = new FormData();
  form.append('file', file);
  form.append('sellerEmail', sellerEmail);
  form.append('gdprConsentConfirmed', String(gdprConsentConfirmed));

  const res = await fetch(`${BASE}/recordings`, {
    method: 'POST',
    headers: { 'X-Seller-Id': currentSellerId },
    body: form,
  });
  if (!res.ok) {
    const err = await res.json().catch(() => ({ error: res.statusText }));
    throw new Error(err.error ?? `HTTP ${res.status}`);
  }
  return res.json();
}

// ── Drafts ──────────────────────────────────────────────────────────────────

export function getDrafts(): Promise<DraftSummaryDto[]> {
  return request<DraftSummaryDto[]>('/drafts');
}

export function getDraft(id: string): Promise<DraftDetailDto> {
  return request<DraftDetailDto>(`/drafts/${id}`);
}

export function updateDraft(id: string, body: UpdateDraftRequest): Promise<void> {
  return request<void>(`/drafts/${id}`, {
    method: 'PUT',
    body: JSON.stringify(body),
  });
}

export function linkDeal(id: string, body: LinkDealRequest): Promise<void> {
  return request<void>(`/drafts/${id}/link-deal`, {
    method: 'POST',
    body: JSON.stringify(body),
  });
}

export function approveDraft(id: string, body: ApproveDraftRequest): Promise<void> {
  return request<void>(`/drafts/${id}/approve`, {
    method: 'POST',
    body: JSON.stringify(body),
  });
}

export function rejectDraft(id: string): Promise<void> {
  return request<void>(`/drafts/${id}/reject`, { method: 'POST', body: '{}' });
}

export function sendEmail(id: string, body: SendEmailRequest): Promise<void> {
  return request<void>(`/drafts/${id}/send-email`, {
    method: 'POST',
    body: JSON.stringify(body),
  });
}
