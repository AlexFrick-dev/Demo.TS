import { referenceApi } from './client';
import type { UnitKind } from './unitType';

/** Подразделение (UnitDTO). */
export interface Unit {
  UId: string;
  MnemoCode: string;
  Name: string;
  UnitTypeUId: string | null;
  ParentUId: string | null;
  /** Из типа подразделения, только для чтения. */
  UnitKind?: UnitKind;
  /** Глубина в дереве — заполняет SPA при раскладке. */
  Depth?: number;
}

export const unitApi = referenceApi<Unit>('Unit');

/** Обход дерева в глубину: родитель, затем дети по мнемокоду. Сироты — в корень. */
export function arrangeTree(units: Unit[]): Unit[] {
  const ids = new Set(units.map((u) => u.UId));
  const children = new Map<string | null, Unit[]>();
  for (const u of units) {
    const parent = u.ParentUId && ids.has(u.ParentUId) ? u.ParentUId : null;
    children.set(parent, [...(children.get(parent) ?? []), u]);
  }

  const result: Unit[] = [];
  const visit = (parent: string | null, depth: number) => {
    const list = (children.get(parent) ?? []).sort((a, b) => a.MnemoCode.localeCompare(b.MnemoCode));
    for (const u of list) {
      result.push({ ...u, Depth: depth });
      visit(u.UId, depth + 1);
    }
  };
  visit(null, 0);
  return result;
}

/** Подразделение и все его потомки — их нельзя назначить родителем. */
export function selfAndDescendants(units: Unit[], uid: string): Set<string> {
  const result = new Set([uid]);
  let added = true;
  while (added) {
    added = false;
    for (const u of units) {
      if (u.ParentUId && result.has(u.ParentUId) && !result.has(u.UId)) {
        result.add(u.UId);
        added = true;
      }
    }
  }
  return result;
}
