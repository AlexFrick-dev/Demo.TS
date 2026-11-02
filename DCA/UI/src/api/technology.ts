import { get, referenceApi, type OperationResult } from './client';

/**
 * Тип операции на подразделении. Без StringEnumConverter — в JSON число.
 * Period — операция с окном (поступление → выдача), значения считаются методами расчёта за окно.
 * Fact — мгновенная по внешнему событию (DateStart = DateFinish), значения приходят готовыми.
 */
export enum OperationUnitType {
  Period = 0,
  Fact = 1,
}

export const operationUnitTypeLabels: Record<OperationUnitType, string> = {
  [OperationUnitType.Period]: 'Периодическая',
  [OperationUnitType.Fact]: 'Фактическая (событие)',
};

/** Технологическая операция на подразделении (TechnologicalOperationUnitDTO). */
export interface OperationUnit {
  UId: string;
  UnitUId: string | null;
  TechnologicalOperationUId: string | null;
  Type: OperationUnitType;
}

const operationUnitController = 'TechnologicalOperationUnit';

export const operationUnitApi = {
  ...referenceApi<OperationUnit>(operationUnitController),
  /** Пара вместе с её методами расчёта — одной транзакцией. */
  removeWithCalcMethods: (uid: string) => get<OperationResult>(operationUnitController, 'RemoveWithCalcMethods', { uid }),
};

/** Параметр технологической операции (TechnologicalOperationParameterDTO). */
export interface OperationParameter {
  UId: string;
  TechnologicalOperationUId: string | null;
  TechnologicalParameterUId: string | null;
}

const operationParameterController = 'TechnologicalOperationParameter';

export const operationParameterApi = {
  ...referenceApi<OperationParameter>(operationParameterController),
  /** Пара вместе с методами расчёта параметра операции на всех подразделениях — одной транзакцией. */
  removeWithCalcMethods: (uid: string) => get<OperationResult>(operationParameterController, 'RemoveWithCalcMethods', { uid }),
};

/** Метод расчёта (CalculationMethod). StringEnumConverter — в JSON имя. */
export type CalculationMethod = 'None' | 'Max' | 'Min' | 'Avg' | 'First' | 'Last' | 'All';

export const calculationMethodLabels: Record<CalculationMethod, string> = {
  Max: 'Максимум',
  Min: 'Минимум',
  Avg: 'Среднее',
  First: 'Первое',
  Last: 'Последнее',
  All: 'Все значения',
  None: 'Не выбран',
};

/** Метод расчёта параметра (TechnologicalParameterCalcMethodDTO). */
export interface CalcMethod {
  UId: string;
  UnitUId: string | null;
  TechnologicalOperationUId: string | null;
  TechnologicalParameterUId: string | null;
  CalculationMethod: CalculationMethod;
}

/** Метод расчёта — измерение: подразделение + операция + параметр. */
export const calcMethodApi = referenceApi<CalcMethod>('TechnologicalParameterCalcMethod');
