import { get, post, type OperationResult, type SavingResult } from "./client";

/** Вид панели набора (SignalSetPanelKind). */
export const PanelKind = { Graph: 1, Table: 2, Stat: 3, Gauge: 4, BarGauge: 5, StateTimeline: 6 } as const;
export type PanelKind = (typeof PanelKind)[keyof typeof PanelKind];

export const panelKindLabels: Record<PanelKind, string> = {
  [PanelKind.Graph]: "График",
  [PanelKind.Table]: "Последние значения",
  [PanelKind.Stat]: "Показатель",
  [PanelKind.Gauge]: "Круговая шкала",
  [PanelKind.BarGauge]: "Полосовая шкала",
  [PanelKind.StateTimeline]: "Лента состояний",
};

/** Панель набора (SignalSetPanelDTO): ширина и высота — в клетках сетки Grafana. */
export interface SignalSetPanel {
  /** Пусто — заголовок по сигналам. */
  Title: string | null;
  Kind: PanelKind;
  /** Колонок из 24. */
  Width: number;
  /** Рядов по 30 px. */
  Height: number;
  /** Положение левого верхнего угла в сетке Grafana. */
  X: number | null;
  Y: number | null;
  /** Ключи рядов сигналов по порядку. */
  SignalCodes: number[];
}

/** Набор сигналов (SignalSetDTO). */
export interface SignalSet {
  UId: string;
  Name: string;
  Description: string | null;
  /** uid дашборда набора в Grafana; выдаёт модуль. */
  DashboardUid: string | null;
  /** Ключи рядов всех сигналов набора; панели раскладывают их, сигнал — не больше чем на одной панели. */
  SignalCodes: number[];
  Panels: SignalSetPanel[];
}

/** Ширина сетки Grafana в колонках. */
export const GRID_WIDTH = 24;
export const WINDOW_ROWS = 12;

export const PANEL_WIDTHS = [
  { value: 6, label: "¼" },
  { value: 8, label: "⅓" },
  { value: 12, label: "½" },
  { value: 16, label: "⅔" },
  { value: 18, label: "¾" },
  { value: 24, label: "Вся ширина" },
];

export const PANEL_HEIGHTS = PANEL_WIDTHS.map(({ value, label }) => ({
  value: value * WINDOW_ROWS / GRID_WIDTH,
  label: value === GRID_WIDTH ? "Вся высота" : label,
}));

export function newPanel(): SignalSetPanel {
  return {
    Title: null,
    Kind: PanelKind.Graph,
    Width: 12,
    Height: 8,
    X: null,
    Y: null,
    SignalCodes: [],
  };
}

export const signalSetApi = {
  list: () => get<SignalSet[]>("SignalSet", "GetList"),
  save: (dto: SignalSet) => post<SavingResult>("SignalSet", "Save", dto),
  remove: (uid: string) => get<OperationResult>("SignalSet", "Remove", { uid }),
};
