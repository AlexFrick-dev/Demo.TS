import { useEffect, useState } from 'react';
import { EMPTY_UID, errorText } from '../api/client';
import { type OpcNode, type OpcServer } from '../api/opcServer';
import { LEVEL_SEPARATOR, periodLabel, SIGNAL_PERIODS, signalApi, type Signal } from '../api/signal';
import { Field } from '../ui/Modal';
import { inputClass } from '../ui/ReferencePage';
import { mnemoFromPath, NodeBrowser } from './NodeBrowser';

interface SignalFieldsProps {
  form: Signal;
  setField: <K extends keyof Signal>(key: K, value: Signal[K]) => void;
  errors: Record<string, string>;
  servers: OpcServer[];
  isNew: boolean;
}

/** Поля попапа сигнала: общие для «Добавить» и создания из узла сервера в режиме адресов. */
export function SignalFields({ form, setField, errors, servers, isNew }: SignalFieldsProps) {
  return (
    <>
      {form.TemplateName && (
        <div className="notice">
          Сигнал заведён шаблоном «{form.TemplateName}». Изменение отвяжет его: сигнал станет ручным, и шаблон перестанет его
          обновлять.
        </div>
      )}
      <Field
        label="Мнемокод"
        required
        error={errors.MnemoCode}
        hint="Уровни через точку, единица — в конце: FURNACE.Z1.TEMP1_C"
      >
        <input
          className={inputClass(errors.MnemoCode, 'mono')}
          autoFocus
          value={form.MnemoCode}
          onChange={(e) => setField('MnemoCode', e.target.value.toUpperCase())}
        />
      </Field>
      <Field label="Описание" error={errors.Name} hint="Необязательно; пусто — мнемокод">
        <input
          className={inputClass(errors.Name)}
          placeholder="Печь, зона 1, термопара 1"
          value={form.Name === form.MnemoCode ? '' : form.Name}
          onChange={(e) => setField('Name', e.target.value)}
        />
      </Field>
      <Field label="Сервер" required error={errors.OpcServerUId}>
        <select
          className={inputClass(errors.OpcServerUId, 'select')}
          value={form.OpcServerUId}
          onChange={(e) => setField('OpcServerUId', e.target.value)}
        >
          <option value={EMPTY_UID} disabled>
            Выберите сервер
          </option>
          {servers.map((s) => (
            <option key={s.UId} value={s.UId}>
              {s.Name}
            </option>
          ))}
        </select>
      </Field>
      <div className="field-row">
        <Field label="Адрес" required error={errors.Address} hint="NodeId: ns=2;s=… или nsu=…;s=…">
          <input
            className={inputClass(errors.Address, 'mono')}
            placeholder="ns=2;s=Furnaces.WBF_Zone1.Temp1"
            value={form.Address}
            onChange={(e) => setField('Address', e.target.value)}
          />
        </Field>
        <Field label="Период" required error={errors.Period}>
          <select
            className={inputClass(errors.Period, 'select')}
            value={form.Period}
            onChange={(e) => setField('Period', Number(e.target.value))}
          >
            {SIGNAL_PERIODS.map((p) => (
              <option key={p} value={p}>
                {periodLabel(p)}
              </option>
            ))}
          </select>
        </Field>
      </div>
      {isNew && <SamplingInterval serverUId={form.OpcServerUId} address={form.Address} />}
      <AddressPicker form={form} setField={setField} />

    </>
  );
}

type IntervalState = { key: string; text: string };

/** Подсказка от сервера для ручного выбора периода; обновляется при смене сервера или адреса. */
function SamplingInterval({ serverUId, address }: { serverUId: string; address: string }) {
  const [state, setState] = useState<IntervalState | null>(null);
  const trimmed = address.trim();
  const key = `${serverUId}\n${trimmed}`;

  useEffect(() => {
    if (serverUId === EMPTY_UID || !trimmed) return;
    let active = true;
    const timer = window.setTimeout(async () => {
      try {
        const result = await signalApi.samplingInterval(serverUId, trimmed);
        if (active) setState({
          key,
          text: result.IsSuccess
            ? result.MinimumSamplingInterval == null
              ? 'Сервер не сообщил интервал'
              : `${result.MinimumSamplingInterval} мс`
            : result.Message ?? 'Не удалось прочитать атрибут',
        });
      } catch (e) {
        if (active) setState({ key, text: errorText(e) });
      }
    }, 250);
    return () => {
      active = false;
      window.clearTimeout(timer);
    };
  }, [serverUId, trimmed, key]);

  const text = serverUId === EMPTY_UID || !trimmed
    ? 'Выбери сервер и адрес узла'
    : state?.key === key ? state.text : 'Чтение с сервера…';

  return <div className="field-hint">MinimumSamplingInterval: {text}</div>;
}

interface AddressPickerProps {
  form: Signal;
  setField: <K extends keyof Signal>(key: K, value: Signal[K]) => void;
}

/** Выбор адреса на сервере: подставляет NodeId, а пустой мнемокод или узел дерева дополняет путём узла. */
function AddressPicker({ form, setField }: AddressPickerProps) {
  const [open, setOpen] = useState(false);
  const noServer = form.OpcServerUId === EMPTY_UID;

  useEffect(() => {
    if (noServer) setOpen(false);
  }, [noServer]);

  function pick(node: OpcNode, path: string[]) {
    setField('Address', node.NodeId);
    // Мнемокод не тронут пользователем: пусто или префикс выбранного узла дерева
    if (form.MnemoCode === '' || form.MnemoCode.endsWith(LEVEL_SEPARATOR)) setField('MnemoCode', mnemoFromPath(path));
  }

  return (
    <div className="conn-check">
      <button
        type="button"
        className="btn"
        disabled={noServer}
        title={noServer ? 'Сначала выберите сервер' : undefined}
        onClick={() => setOpen((x) => !x)}
      >
        {open ? 'Скрыть узлы сервера' : 'Выбрать на сервере'}
      </button>
      {open && <NodeBrowser serverUId={form.OpcServerUId} selected={form.Address} onPick={pick} />}
    </div>
  );
}
