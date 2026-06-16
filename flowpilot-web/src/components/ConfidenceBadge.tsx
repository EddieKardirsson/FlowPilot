interface Props {
  score: number;
}

export function ConfidenceBadge({ score }: Props) {
  const pct = Math.round(score * 100);
  const cls =
    score >= 0.85 ? 'confidence-high' :
    score >= 0.7  ? 'confidence-mid'  :
                    'confidence-low';

  return (
    <span className={`confidence-badge ${cls}`} title={`Konfidens: ${pct}%`}>
      {pct}%
    </span>
  );
}
