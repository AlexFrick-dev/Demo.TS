import { opcServerApi, type OpcServer } from '../api/opcServer';
import { CheckButton } from '../ui/CheckButton';

/** Проверка соединения с сервером по адресу из формы. */
export function ConnectionCheck({ server }: { server: OpcServer }) {
  async function run() {
    const r = await opcServerApi.checkConnection(server);
    const text = r.IsSuccess
      ? [r.Product || 'Сервер отвечает', r.State, r.Security && `безопасность ${r.Security}`].filter(Boolean).join(' · ')
      : (r.Message ?? 'Нет ответа');
    return { ok: r.IsSuccess, text, elapsedMs: r.ElapsedMs };
  }

  return <CheckButton label="Проверить соединение" run={run} resetKey={server.Endpoint} />;
}
