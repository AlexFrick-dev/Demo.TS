import { get, post, type SavingResult } from './client';

/** Измерение DCA (MeasurementDTO): приходит по шине, в TS к нему добавляется сигнал. */
export interface Measurement {
  UId: string;
  UnitCode: string;
  UnitName: string | null;
  OperationCode: string;
  OperationName: string | null;
  ParameterCode: string;
  ParameterName: string | null;
  UnitMeasure: string | null;
  /** Агрегат расчёта: число или имя — как сериализует модуль. */
  CalculationMethod: number | string;
  /** Мнемокод сигнала; null — не задан. */
  SignalMnemoCode: string | null;
  /** Ключ ряда сигнала — для ссылок на Grafana. */
  SignalCode: number | null;
  SignalName: string | null;
}

export const measurementApi = {
  list: () => get<Measurement[]>('Measurement', 'GetList'),
  /** Меняет только сигнал; пустой мнемокод снимает связь. */
  save: (dto: Measurement) => post<SavingResult>('Measurement', 'Save', dto),
};

const methods: Record<string, string> = {
  None: 'Не задан',
  Max: 'Максимум',
  Min: 'Минимум',
  Avg: 'Среднее',
  First: 'Первое',
  Last: 'Последнее',
  All: 'Все точки',
};

// Числа — как CalculationMethod пакета MES: None = -1, дальше по порядку
const methodNames = ['Max', 'Min', 'Avg', 'First', 'Last', 'All'];

function methodName(value: number | string) {
  return typeof value === 'number' ? (value < 0 ? 'None' : methodNames[value]) : value;
}

/** Агрегату не нужен сигнал. */
export function isNoMethod(value: number | string) {
  return methodName(value) === 'None';
}

/** Подпись агрегата по-русски. */
export function methodLabel(value: number | string) {
  const name = methodName(value);
  return methods[name] ?? String(value);
}
