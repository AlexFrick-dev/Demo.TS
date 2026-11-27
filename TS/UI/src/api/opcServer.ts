import { get, post, referenceApi } from './client';

/** Сервер OPC UA (OpcServerDTO). */
export interface OpcServer {
  UId: string;
  Name: string;
  Endpoint: string;
}

/** Результат проверки соединения (OpcConnectionCheckDTO). */
export interface OpcConnectionCheck {
  IsSuccess: boolean;
  /** Текст ошибки; при успехе пусто. */
  Message: string | null;
  Product: string | null;
  State: string | null;
  Security: string | null;
  ElapsedMs: number;
}

/** Узел адресного пространства (OpcNodeDTO). */
export interface OpcNode {
  /** nsu=…;s=… — годится в адрес сигнала. */
  NodeId: string;
  /** Имя узла — уровень мнемокода. */
  BrowseName: string;
  DisplayName: string;
  /** Переменная — можно выбрать сигналом. */
  IsVariable: boolean;
  /** Есть дети — можно раскрыть (у Simatic и переменная-структура). */
  HasChildren: boolean;
  DataType: string | null;
}

/** Дети узла (OpcBrowseDTO). */
export interface OpcBrowse {
  IsSuccess: boolean;
  Message: string | null;
  Nodes: OpcNode[];
}

export const opcServerApi = {
  ...referenceApi<OpcServer>('OpcServer'),
  /** Подключается к серверу по адресу из формы — сохранять сервер не нужно. */
  checkConnection: (dto: OpcServer) => post<OpcConnectionCheck>('OpcServer', 'CheckConnection', dto),
  /** Дети узла сервера; без nodeId — папка Objects. */
  browse: (serverUId: string, nodeId?: string) =>
    get<OpcBrowse>('OpcServer', 'Browse', nodeId ? { serverUId, nodeId } : { serverUId }),
};
