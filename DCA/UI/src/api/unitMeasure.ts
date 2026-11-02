import { referenceApi } from './client';

/** Единица измерения (UnitMeasureDTO). */
export interface UnitMeasure {
  UId: string;
  Code: number | null;
  MnemoCode: string;
  Name: string;
  ShortName: string | null;
  Precision: number;
}

export const unitMeasureApi = referenceApi<UnitMeasure>('UnitMeasure');
