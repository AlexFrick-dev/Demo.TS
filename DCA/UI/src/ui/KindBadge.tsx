import { unitKindLabel, type UnitKind } from '../api/unitType';

/** Цветная метка вида подразделения. */
export function KindBadge({ kind }: { kind: UnitKind | undefined }) {
  const label = unitKindLabel(kind);
  return label ? <span className={`kind kind-${kind}`}>{label}</span> : <span className="muted">—</span>;
}
