import { post, referenceApi, type SavingResult } from './client';

export interface SignalStateMapping {
  Code: number | null;
  Label: string;
  Color: string;
}

/** Сигнал (SignalDTO). */
export interface Signal {
  UId: string;
  /** Ключ ряда; выдаёт модуль при создании. */
  Code: number | null;
  /** Уровни через точку, единица — суффикс последнего уровня: FURNACE.Z1.TEMP1_C. */
  MnemoCode: string;
  Name: string;
  OpcServerUId: string;
  OpcServerName: string | null;
  Address: string;
  /** Период сэмплирования подписки, мс. */
  Period: number;
  /** Шаблон, которым сигнал заведён; null — вручную. */
  TemplateUId?: string | null;
  TemplateName?: string | null;
  StateMappings?: SignalStateMapping[];
}

/** Результат разового чтения узла (OpcTagCheckDTO). */
export interface OpcTagCheck {
  /** Значение прочитано со статусом Good. */
  IsSuccess: boolean;
  /** Текст ошибки или плохого статуса; при успехе пусто. */
  Message: string | null;
  Value: string | null;
  DataType: string | null;
  Status: string | null;
  /** Метка времени источника, UTC. */
  SourceTimestamp: string | null;
  ElapsedMs: number;
}

export interface OpcSamplingInterval {
  IsSuccess: boolean;
  Message: string | null;
  /** Атрибут MinimumSamplingInterval узла, мс; null — сервер не сообщил его. */
  MinimumSamplingInterval: number | null;
}

const signalReferenceApi = referenceApi<Signal>('Signal');

export const signalApi = {
  ...signalReferenceApi,
  save: (dto: Signal) => signalReferenceApi.save({ ...dto, StateMappings: undefined }),
  saveStates: (uid: string, states: SignalStateMapping[]) =>
    post<SavingResult>('Signal', 'SaveStates', { UId: uid, StateMappings: states }),
  /** Читает значение узла по серверу и адресу из формы — сохранять сигнал не нужно. */
  checkTag: (dto: Signal) => post<OpcTagCheck>('Signal', 'CheckTag', dto),
  /** Читает MinimumSamplingInterval узла по серверу и адресу из формы. */
  samplingInterval: (serverUId: string, address: string) =>
    post<OpcSamplingInterval>('Signal', 'SamplingInterval', { OpcServerUId: serverUId, Address: address }),
};

/** Допустимые периоды сэмплирования, мс — как SignalPeriods модуля. */
export const SIGNAL_PERIODS = [100, 500, 1000, 10000] as const;

/** Разделитель уровней мнемокода. */
export const LEVEL_SEPARATOR = '.';

/** «1000» → «1 с», «500» → «500 мс». */
export function periodLabel(ms: number) {
  return ms >= 1000 ? `${ms / 1000} с` : `${ms} мс`;
}
