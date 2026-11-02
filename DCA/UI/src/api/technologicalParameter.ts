import { referenceApi } from './client';

/** Технологический параметр (TechnologicalParameterDTO). */
export interface TechnologicalParameter {
  UId: string;
  MnemoCode: string;
  Name: string;
  UnitMeasureUId: string | null;
  /** Только для отображения в списке. */
  UnitMeasureShortName?: string | null;
}

export const technologicalParameterApi = referenceApi<TechnologicalParameter>('TechnologicalParameter');
