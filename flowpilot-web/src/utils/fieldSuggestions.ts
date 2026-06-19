import type { FieldSuggestionDto } from '../types';

/** Svenska etiketter för Pipedrive-fält (API-nycklar döljs för säljaren). */
export const FIELD_LABELS: Record<string, string> = {
  deal_value:          'Affärsvärde',
  close_time:            'Förväntat avslutsdatum',
  expected_close_date:   'Förväntat avslutsdatum',
  next_activity_date:    'Nästa aktivitet (datum)',
  next_activity_note:    'Nästa aktivitet (anteckning)',
  stage_id:              'Säljsteg',
  contact_email:         'Kontakt – e-post',
  contact_name:          'Kontakt – namn',
  contact_phone:         'Kontakt – telefon',
  title:                 'Deal-titel',
  label:                 'Etikett',
  probability:           'Sannolikhet',
  owner_id:              'Deal-ägare',
};

const STAGE_LABELS: Record<string, string> = {
  lead:         'Lead',
  qualified:    'Kvalificerad',
  proposal:     'Offert',
  negotiation:  'Förhandling',
  won:          'Vunnen',
  lost:         'Förlorad',
};

const VALUE_CHANGE_THRESHOLD = 50_000;
const CONFIDENCE_THRESHOLD = 0.6;
const WON_LOST = new Set(['won', 'lost']);

/** Whitelist enligt FieldWhitelist.cs – fält utanför listan flaggas i backend. */
const WHITELISTED_FIELDS = new Set([
  'stage_id', 'next_activity_note', 'next_activity_date', 'deal_value',
  'label', 'expected_close_date', 'probability',
]);

export function formatStageId(stageId: string): string {
  return STAGE_LABELS[stageId.toLowerCase()] ?? stageId;
}

export function formatDealValue(value: number): string {
  return `${value.toLocaleString('sv-SE')} kr`;
}

export function getFieldLabel(fieldKey: string): string {
  return FIELD_LABELS[fieldKey.toLowerCase()]
    ?? fieldKey.replace(/_/g, ' ').replace(/^\w/, c => c.toUpperCase());
}

export function formatFieldValue(fieldKey: string, value: string): string {
  const key = fieldKey.toLowerCase();

  if (key === 'deal_value') {
    const num = parseFloat(value.replace(/\s/g, ''));
    if (!isNaN(num)) return `${num.toLocaleString('sv-SE')} kr`;
  }

  if (key.includes('date') || key === 'close_time' || key === 'expected_close_date') {
    const d = new Date(value);
    if (!isNaN(d.getTime())) {
      return d.toLocaleDateString('sv-SE', { year: 'numeric', month: 'short', day: 'numeric' });
    }
  }

  if (key === 'stage_id') {
    return STAGE_LABELS[value.toLowerCase()] ?? value;
  }

  if (key === 'probability') {
    const num = parseFloat(value);
    if (!isNaN(num)) return num <= 1 ? `${Math.round(num * 100)} %` : `${num} %`;
  }

  return value;
}

export function getConfidenceLabel(score: number): { text: string; cls: 'high' | 'mid' | 'low' } {
  const pct = Math.round(score * 100);
  if (score >= 0.85) return { text: `AI är ganska säker (${pct} %)`, cls: 'high' };
  if (score >= 0.7)  return { text: `Dubbelkolla gärna (${pct} %)`, cls: 'mid' };
  return { text: `AI var osäker (${pct} %)`, cls: 'low' };
}

/** Förklaring till varför ett fält kräver extra uppmärksamhet (speglar DraftValidator). */
export function getFieldAttentionReason(fs: FieldSuggestionDto): string | null {
  if (fs.status === 'NeedsVerification') {
    return 'AI var osäker i samtalet – kontrollera att värdet stämmer.';
  }

  if (fs.status !== 'RequiresExplicitConfirmation') return null;

  const key = fs.fieldKey.toLowerCase();
  const val = fs.proposedValue.toLowerCase();

  if (!WHITELISTED_FIELDS.has(key)) {
    return 'Detta fält kräver extra kontroll innan det skrivs till Pipedrive.';
  }

  if (key === 'stage_id' && WON_LOST.has(val)) {
    return val === 'won'
      ? 'Att stänga affären som vunnen kräver ditt uttryckliga godkännande.'
      : 'Att markera affären som förlorad kräver ditt uttryckliga godkännande.';
  }

  if (key === 'deal_value') {
    const num = parseFloat(fs.proposedValue.replace(/\s/g, ''));
    if (!isNaN(num) && num > VALUE_CHANGE_THRESHOLD) {
      return `Stort belopp (över ${VALUE_CHANGE_THRESHOLD.toLocaleString('sv-SE')} kr) – bekräfta att värdet stämmer.`;
    }
  }

  if (key === 'owner_id') {
    return 'Byte av deal-ägare kräver ditt uttryckliga godkännande.';
  }

  if (fs.confidenceScore < CONFIDENCE_THRESHOLD) {
    return 'Låg säkerhet – bekräfta manuellt om du vill att värdet ska sparas.';
  }

  return 'Denna ändring kräver ditt uttryckliga godkännande.';
}

/** Räknar antal förslag per fältnyckel (för dubblett-varning). */
export function countByFieldKey(suggestions: FieldSuggestionDto[]): Map<string, number> {
  const counts = new Map<string, number>();
  for (const fs of suggestions) {
    const key = fs.fieldKey.toLowerCase();
    counts.set(key, (counts.get(key) ?? 0) + 1);
  }
  return counts;
}

export function hasDuplicateFieldKeys(suggestions: FieldSuggestionDto[]): boolean {
  return [...countByFieldKey(suggestions).values()].some(c => c > 1);
}

/** Index inom dubblettgrupp (1-baserat), undefined om unikt fält. */
export function duplicateIndex(
  fs: FieldSuggestionDto,
  all: FieldSuggestionDto[],
): { index: number; total: number } | undefined {
  const key = fs.fieldKey.toLowerCase();
  const siblings = all.filter(s => s.fieldKey.toLowerCase() === key);
  if (siblings.length <= 1) return undefined;
  const index = siblings.findIndex(s => s.id === fs.id) + 1;
  return { index, total: siblings.length };
}
