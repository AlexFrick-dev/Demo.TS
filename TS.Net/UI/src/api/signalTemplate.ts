import { get, post, type SavingResult } from './client';

/** Шаблон сигналов (SignalTemplateDTO). */
export interface SignalTemplate {
  UId: string;
  Name: string;
  /** Уровни BrowseName от Objects через «/»: Furnaces/WBF_Zone{zone}_Burner{burner}/{sig}. */
  Path: string;
  /** Маска мнемокода из захватов; пусто — путь узла через точку. */
  MnemoMask: string | null;
  /** Описания по уровням мнемокода через «/»: уровни, последний — сигнал; пусто — описание сигнала = мнемокод. */
  NameMask: string | null;
  /** Типы значений через запятую; пусто — любой. */
  DataTypes: string | null;
  /** Исключаемые маски BrowseName переменной через «;». */
  Exclude: string | null;
  /** Период, мс; при PeriodFromNode — запасной. */
  Period: number;
  /** Период из MinimumSamplingInterval узла. */
  PeriodFromNode: boolean;
  ServerUIds: string[];
  /** Сигналов, заведённых шаблоном. */
  SignalCount: number;
}

/** Что обход сделает с узлом (TemplateScanStatus). */
export enum ScanStatus {
  Create = 0,
  Update = 1,
  Same = 2,
  Manual = 3,
  OtherTemplate = 4,
  Claimed = 5,
  Conflict = 6,
  Unbind = 7,
}

/** Строка итога обхода (TemplateScanRowDTO). */
export interface ScanRow {
  Status: ScanStatus;
  TemplateUId: string;
  TemplateName: string;
  Path: string | null;
  Address: string;
  MnemoCode: string;
  Name: string;
  Period: number;
  SignalUId: string | null;
  Note: string | null;
}

/** Уровень мнемокода с описанием из шаблона (TemplateLevelDTO). */
export interface ScanLevel {
  MnemoCode: string;
  Name: string;
  /** Текущее описание; уровня ещё нет — null. */
  OldName: string | null;
}

/** Итог обхода (TemplateScanDTO). */
export interface ScanResult {
  IsSuccess: boolean;
  Message: string | null;
  /** Изменения записаны; превью — false. */
  Applied: boolean;
  ServerName: string | null;
  Rows: ScanRow[];
  /** Уровни, которые получат описание: новые и неправленые. */
  Levels: ScanLevel[];
  ElapsedMs: number;
}

const C = 'SignalTemplate';

export const signalTemplateApi = {
  list: () => get<SignalTemplate[]>(C, 'GetList'),
  save: (dto: SignalTemplate) => post<SavingResult>(C, 'Save', dto),
  remove: (uid: string) => get<SavingResult>(C, 'Remove', { uid }),
  /** Шаблоны сервера по приоритету. */
  order: (serverUId: string) => get<string[]>(C, 'GetOrder', { serverUId }),
  reorder: (serverUId: string, templateUIds: string[]) =>
    post<SavingResult>(C, 'Reorder', { ServerUId: serverUId, TemplateUIds: templateUIds }),
  /** Превью шаблона из формы — ничего не пишет. */
  preview: (template: SignalTemplate, serverUId: string) =>
    post<ScanResult>(C, 'Preview', { Template: template, ServerUId: serverUId }),
  /** Обход всех шаблонов сервера; apply — записать изменения. */
  scan: (serverUId: string, apply: boolean) =>
    post<ScanResult>(C, `Scan?serverUId=${serverUId}&apply=${apply}`, null),
  /** Привязать ручные сигналы к шаблону. */
  adopt: (templateUId: string, signalUIds: string[]) =>
    post<SavingResult>(C, 'Adopt', { TemplateUId: templateUId, SignalUIds: signalUIds }),
};

/** Подпись и класс статуса строки обхода. */
export const STATUS: Record<ScanStatus, { label: string; kind: 'add' | 'change' | 'same' | 'skip' | 'warn' }> = {
  [ScanStatus.Create]: { label: 'новый', kind: 'add' },
  [ScanStatus.Update]: { label: 'изменится', kind: 'change' },
  [ScanStatus.Same]: { label: 'без изменений', kind: 'same' },
  [ScanStatus.Manual]: { label: 'ручной', kind: 'skip' },
  [ScanStatus.OtherTemplate]: { label: 'другой шаблон', kind: 'skip' },
  [ScanStatus.Claimed]: { label: 'перехвачен', kind: 'skip' },
  [ScanStatus.Conflict]: { label: 'конфликт', kind: 'warn' },
  [ScanStatus.Unbind]: { label: 'отвяжется', kind: 'warn' },
};
