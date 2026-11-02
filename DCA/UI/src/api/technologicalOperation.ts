import { referenceApi } from './client';

/** Технологическая операция (TechnologicalOperationDTO). */
export interface TechnologicalOperation {
  UId: string;
  MnemoCode: string;
  Name: string;
}

export const technologicalOperationApi = referenceApi<TechnologicalOperation>('TechnologicalOperation');
