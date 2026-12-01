import { useEffect, useState } from 'react';
import { EMPTY_UID } from '../api/client';
import { type OpcNode, type OpcServer } from '../api/opcServer';
import { LEVEL_SEPARATOR, periodLabel, SIGNAL_PERIODS, type Signal, type SignalStateMapping } from '../api/signal';
import { Field } from '../ui/Modal';
import { inputClass } from '../ui/ReferencePage';
import { mnemoFromPath, NodeBrowser } from './NodeBrowser';

interface SignalFieldsProps {
  form: Signal;
  setField: <K extends keyof Signal>(key: K, value: Signal[K]) => void;
  errors: Record<string, string>;
  servers: OpcServer[];
}

/** Поля попапа сигнала: общие для «Добавить» и создания из узла сервера в режиме адресов. */
export function SignalFields({ form, setField, errors, servers }: SignalFieldsProps) {
  const states = form.StateMappings ?? [];
  function updateState(index: number, patch: Partial<SignalStateMapping>) {
    setField('StateMappings', states.map((state, i) => i === index ? { ...state, ...patch } : state));
  }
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
      <AddressPicker form={form} setField={setField} />
      <fieldset>
        <legend>Состояния для ленты Grafana</legend>
        {states.length > 0 && (
          <table>
            <thead><tr><th>Код</th><th>Подпись</th><th>Цвет</th><th /></tr></thead>
            <tbody>{states.map((state, i) => (
              <tr key={i}>
                <td><input aria-label="Код состояния" className="input" type="number" step="1"
                  min="-2147483648" max="2147483647" required value={state.Code ?? ''}
                  onChange={e => updateState(i, { Code: e.target.value === '' ? null : Number(e.target.value) })} /></td>
                <td><input aria-label="Подпись состояния" className="input" required value={state.Label}
                  onChange={e => updateState(i, { Label: e.target.value })} /></td>
                <td><input aria-label="Цвет состояния" type="color" value={state.Color}
                  onChange={e => updateState(i, { Color: e.target.value })} /></td>
                <td><button type="button" className="btn" aria-label="Удалить состояние"
                  onClick={() => setField('StateMappings', states.filter((_, n) => n !== i))}>×</button></td>
              </tr>
            ))}</tbody>
          </table>
        )}
        {errors.StateMappings && <p role="alert">{errors.StateMappings}</p>}
        <button type="button" className="btn" onClick={() => setField('StateMappings',
          [...states, { Code: null, Label: '', Color: '#5794f2' }])}>Добавить состояние</button>
      </fieldset>
    </>
  );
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
