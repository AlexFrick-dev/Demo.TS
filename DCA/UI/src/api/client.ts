// Корень модуля DCA: SPA живёт в <модуль>/ui/, WebApi — <модуль>/{controller}/{action}.
const moduleRoot = import.meta.env.BASE_URL.replace(/ui\/$/, '');

/** Результат сохранения платформы (SavingResult). */
export interface SavingResult {
  IsSuccess: boolean;
  Message: string | null;
  UId: string;
  ValidationErrors: Record<string, string> | null;
}

/** Результат операции платформы (OperationResult). */
export interface OperationResult {
  IsSuccess: boolean;
  Message: string | null;
}

/** Ошибка ответа модуля: в message — текст для пользователя, без трассировки. */
export class ApiError extends Error {
  constructor(
    message: string,
    readonly status: number,
  ) {
    super(message);
  }
}

async function toApiError(response: Response): Promise<ApiError> {
  const text = await response.text();
  let message = `${response.status} ${response.statusText}`;
  try {
    // WebApi: { Message } — своё сообщение; { ExceptionMessage } — необработанное исключение.
    const body = JSON.parse(text) as { Message?: string; ExceptionMessage?: string };
    message = body.ExceptionMessage || body.Message || message;
  } catch {
    if (text) message = text;
  }
  return new ApiError(message, response.status);
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(moduleRoot + path, {
    ...init,
    headers: { Accept: 'application/json', ...init?.headers },
  });
  if (!response.ok) throw await toApiError(response);
  return (await response.json()) as T;
}

/** Текст ошибки для пользователя. */
export function errorText(e: unknown) {
  return e instanceof Error ? e.message : String(e);
}

export function get<T>(controller: string, action: string, query?: Record<string, string>): Promise<T> {
  const qs = query ? `?${new URLSearchParams(query)}` : '';
  return request<T>(`${controller}/${action}${qs}`);
}

export function post<T>(controller: string, action: string, body: unknown): Promise<T> {
  return request<T>(`${controller}/${action}`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  });
}

/** CRUD справочника поверх платформенного ControllerBase. */
export interface ReferenceApi<T> {
  list: () => Promise<T[]>;
  save: (dto: T) => Promise<SavingResult>;
  remove: (uid: string) => Promise<OperationResult>;
}

export function referenceApi<T>(controller: string): ReferenceApi<T> {
  return {
    list: () => get<T[]>(controller, 'GetList'),
    save: (dto) => post<SavingResult>(controller, 'Save', dto),
    remove: (uid) => get<OperationResult>(controller, 'Remove', { uid }),
  };
}

export const EMPTY_UID = '00000000-0000-0000-0000-000000000000';
