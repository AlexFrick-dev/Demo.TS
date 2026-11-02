import { referenceApi } from './client';

/**
 * Вид подразделения (Promatis.MES.Domain.Interface.UnitKind).
 * Перечисление помечено StringEnumConverter — в JSON приходит и уходит имя, не число.
 */
export type UnitKind = 'None' | 'Production' | 'Transport' | 'Storage' | 'Department' | 'Position';

export const unitKindLabels: Record<Exclude<UnitKind, 'None'>, string> = {
  Department: 'Цех',
  Production: 'Производство',
  Storage: 'Склад',
  Transport: 'Транспорт',
  Position: 'Позиция',
};

/** Подпись вида; для None и неизвестных — null. */
export const unitKindLabel = (kind: UnitKind | undefined) =>
  kind && kind !== 'None' ? (unitKindLabels[kind] ?? kind) : null;

/** Тип подразделения (UnitTypeDTO). */
export interface UnitType {
  UId: string;
  MnemoCode: string;
  Name: string;
  UnitKind: UnitKind;
}

export const unitTypeApi = referenceApi<UnitType>('UnitType');
