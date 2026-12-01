import { get } from './client';
import { LEVEL_SEPARATOR } from './signal';

/** Настройки ссылок на Grafana (GrafanaSettingsDTO). */
export interface GrafanaSettings {
  /** Адрес Grafana так, как его видит браузер; пусто — ссылок нет. */
  Url: string | null;
  SignalsDashboard: string;
  MeasurementsDashboard: string;
}

/** Отбор дашборда измерений: мнемокоды DCA; пусто — без отбора. Подразделение включает вложенные. */
export interface MeasurementFilter {
  unit?: string;
  operation?: string;
  parameter?: string;
}

/** Ссылка на дашборд измерений с отбором. */
export function measurementsDashboardUrl(settings: GrafanaSettings, filter: MeasurementFilter) {
  const query = new URLSearchParams({
    'var-unit': filter.unit ?? '',
    'var-operation': filter.operation ?? '',
    'var-parameter': filter.parameter ?? '',
    'var-signal': '$__all',
  });
  return `${settings.Url}/d/${settings.MeasurementsDashboard}?${query}`;
}

/**
 * Адрес из одного порта (":3001") — Grafana на том же хосте, с которого открыт UI:
 * стенд открывают и с localhost, и по адресу сервера.
 */
function resolveUrl(url: string | null) {
  if (!url?.startsWith(':')) return url;
  return `${location.protocol}//${location.hostname}${url}`;
}

export const grafanaApi = {
  settings: async () => {
    const settings = await get<GrafanaSettings>('Grafana', 'GetSettings');
    return { ...settings, Url: resolveUrl(settings.Url) };
  },
};

/** Узел сигнала — мнемокод без последнего уровня; у сигнала из одного уровня узла нет. */
export function nodeOf(mnemoCode: string) {
  const cut = mnemoCode.lastIndexOf(LEVEL_SEPARATOR);
  return cut < 0 ? null : mnemoCode.slice(0, cut);
}

/**
 * Ссылка на дашборд рядов с выбранным узлом — переменные дашборда signals.json:
 * участок — первый уровень узла, агрегат — первые два, узел — весь путь.
 * signalCodes — отметить только эти сигналы; пусто — все сигналы узла.
 */
export function signalsDashboardUrl(settings: GrafanaSettings, node: string, signalCodes: number[] = []) {
  const levels = node.split(LEVEL_SEPARATOR);
  const query = new URLSearchParams({
    'var-area': levels[0],
    'var-unit': levels.slice(0, 2).join(LEVEL_SEPARATOR),
    'var-node': node,
  });
  if (signalCodes.length === 0) query.append('var-signal', '$__all');
  for (const code of signalCodes) query.append('var-signal', String(code));
  return `${settings.Url}/d/${settings.SignalsDashboard}?${query}`;
}
