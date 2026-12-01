import { EMPTY_UID } from '../api/client';
import { opcServerApi, type OpcServer } from '../api/opcServer';
import { ConnectionCheck } from './ConnectionCheck';
import { IconServer } from '../ui/icons';
import { Field } from '../ui/Modal';
import { inputClass, ReferencePage } from '../ui/ReferencePage';

export function OpcServerPage() {
  return (
    <ReferencePage<OpcServer>
      api={opcServerApi}
      title="Серверы OPC UA"
      subtitle="ПЛК или серверы, с которых Telegraf опрашивает сигналы."
      icon={<IconServer size={22} />}
      noun="сервер"
      gender="m"
      newTitle="Новый сервер"
      emptyHint="Добавьте первый — например, симулятор стенда."
      emptyItem={() => ({ UId: EMPTY_UID, Name: '', Endpoint: 'opc.tcp://' })}
      sort={(a, b) => a.Name.localeCompare(b.Name)}
      searchBy={(x) => [x.Name, x.Endpoint]}
      nameOf={(x) => x.Name}
      captionOf={(x) => x.Endpoint}
      columns={[
        { header: 'Наименование', render: (x) => x.Name },
        { header: 'Адрес подключения', render: (x) => <span className="mono">{x.Endpoint}</span> },
      ]}
      renderForm={({ form, setField, errors }) => (
        <>
          <Field label="Наименование" required error={errors.Name}>
            <input
              className={inputClass(errors.Name)}
              placeholder="Симулятор"
              autoFocus
              value={form.Name}
              onChange={(e) => setField('Name', e.target.value)}
            />
          </Field>
          <Field
            label="Адрес подключения"
            required
            error={errors.Endpoint}
            hint="Как его видит контейнер Telegraf, например opc.tcp://host.docker.internal:4841"
          >
            <input
              className={inputClass(errors.Endpoint, 'mono')}
              value={form.Endpoint}
              onChange={(e) => setField('Endpoint', e.target.value)}
            />
          </Field>
          <ConnectionCheck server={form} />
        </>
      )}
    />
  );
}
