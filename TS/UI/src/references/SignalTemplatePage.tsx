import { useCallback, useEffect, useMemo, useState } from 'react';
import { EMPTY_UID, errorText } from '../api/client';
import { opcServerApi, type OpcNode, type OpcServer } from '../api/opcServer';
import { periodLabel, SIGNAL_PERIODS } from '../api/signal';
import {
  ScanStatus,
  signalTemplateApi,
  STATUS,
  type ScanResult,
  type ScanRow,
  type SignalTemplate,
} from '../api/signalTemplate';
import { Skeleton } from '../ui/common';
import { useConfirm } from '../ui/confirm';
import { IconLayers, IconPencil, IconPlay, IconPlus, IconTrash } from '../ui/icons';
import { PageHeader } from '../ui/Layout';
import { Field, Modal } from '../ui/Modal';
import { inputClass } from '../ui/ReferencePage';
import { useToast } from '../ui/toast';
import { NodeBrowser } from './NodeBrowser';

/** Строк итога обхода в таблице: на весь сервер их тысячи. */
const ROW_LIMIT = 500;

function emptyTemplate(): SignalTemplate {
  return {
    UId: EMPTY_UID,
    Name: '',
    Path: '',
    MnemoMask: '',
    NameMask: '',
    DataTypes: 'Double,Float,Int32,Int16,UInt32,UInt16,Boolean',
    Exclude: '',
    Period: 1000,
    PeriodFromNode: true,
    ServerUIds: [],
    SignalCount: 0,
  };
}

/** Шаблоны сигналов: правила, по которым модуль сам заводит сигналы из дерева сервера. */
export function SignalTemplatePage() {
  const toast = useToast();
  const confirm = useConfirm();
  const [templates, setTemplates] = useState<SignalTemplate[] | null>(null);
  const [servers, setServers] = useState<OpcServer[]>([]);
  const [form, setForm] = useState<SignalTemplate | null>(null);

  const load = useCallback(async () => {
    try {
      const [list, srv] = await Promise.all([signalTemplateApi.list(), opcServerApi.list()]);
      setTemplates(list);
      setServers([...srv].sort((a, b) => a.Name.localeCompare(b.Name)));
    } catch (e) {
      setTemplates([]);
      toast.error(errorText(e));
    }
  }, [toast]);

  useEffect(() => {
    void load();
  }, [load]);

  const serverName = useMemo(() => new Map(servers.map((s) => [s.UId, s.Name])), [servers]);

  async function remove(t: SignalTemplate) {
    const ok = await confirm({
      title: 'Удалить шаблон?',
      text: (
        <>
          «{t.Name}» будет удалён. Его сигналы ({t.SignalCount}) останутся и станут ручными.
        </>
      ),
      confirmText: 'Удалить',
      danger: true,
    });
    if (!ok) return;
    try {
      await signalTemplateApi.remove(t.UId);
      toast.success(`«${t.Name}» удалён`);
      await load();
    } catch (e) {
      toast.error(errorText(e));
    }
  }

  return (
    <>
      <PageHeader
        section="Справочники"
        title="Шаблоны сигналов"
        subtitle="Модуль обходит дерево сервера по шаблону и сам заводит сигналы для новых узлов."
        actions={
          <div className="header-actions">
            <button className="btn btn-primary" onClick={() => setForm(emptyTemplate())}>
              <IconPlus /> Добавить
            </button>
          </div>
        }
      />

      <div className="card">
        {templates === null ? (
          <Skeleton />
        ) : templates.length === 0 ? (
          <div className="empty">
            <div className="empty-icon">
              <IconLayers size={22} />
            </div>
            <div className="empty-title">Шаблонов пока нет</div>
            <div>Опишите путь в дереве сервера — например, Furnaces/{'{inst}'}/{'{sig}'}.</div>
            <button className="btn btn-primary" onClick={() => setForm(emptyTemplate())}>
              <IconPlus /> Добавить
            </button>
          </div>
        ) : (
          <div className="table-scroll">
            <table className="table">
              <thead>
                <tr>
                  <th>Название</th>
                  <th>Путь</th>
                  <th>Серверы</th>
                  <th className="num shrink">Сигналов</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {templates.map((t) => (
                  <tr key={t.UId} onDoubleClick={() => setForm({ ...t })}>
                    <td>{t.Name}</td>
                    <td className="mono">{t.Path}</td>
                    <td>
                      {t.ServerUIds.length === 0 ? (
                        <span className="muted">не применён</span>
                      ) : (
                        t.ServerUIds.map((u) => serverName.get(u) ?? '?').join(', ')
                      )}
                    </td>
                    <td className="num shrink">{t.SignalCount}</td>
                    <td className="actions">
                      <button className="icon-btn" title="Изменить" onClick={() => setForm({ ...t })}>
                        <IconPencil />
                      </button>
                      <button className="icon-btn danger" title="Удалить" onClick={() => remove(t)}>
                        <IconTrash />
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {templates && templates.length > 0 && servers.length > 0 && (
        <ServerOrder servers={servers} templates={templates} onScanned={load} />
      )}

      {form && (
        <TemplateForm
          initial={form}
          servers={servers}
          onClose={() => setForm(null)}
          onSaved={async () => {
            setForm(null);
            await load();
          }}
        />
      )}
    </>
  );
}

interface ServerOrderProps {
  servers: OpcServer[];
  templates: SignalTemplate[];
  onScanned: () => void;
}

/** Шаблоны сервера по приоритету и обход сервера вручную. */
function ServerOrder({ servers, templates, onScanned }: ServerOrderProps) {
  const toast = useToast();
  const [serverUId, setServerUId] = useState(servers[0].UId);
  const [order, setOrder] = useState<string[] | null>(null);
  const [busy, setBusy] = useState(false);
  const [result, setResult] = useState<ScanResult | null>(null);

  const byUId = useMemo(() => new Map(templates.map((t) => [t.UId, t])), [templates]);

  useEffect(() => {
    let alive = true;
    setOrder(null);
    signalTemplateApi
      .order(serverUId)
      .then((o) => alive && setOrder(o))
      .catch((e) => alive && toast.error(errorText(e)));
    return () => {
      alive = false;
    };
  }, [serverUId, templates, toast]);

  async function move(index: number, delta: number) {
    if (!order) return;
    const next = [...order];
    [next[index], next[index + delta]] = [next[index + delta], next[index]];
    setOrder(next);
    try {
      await signalTemplateApi.reorder(serverUId, next);
    } catch (e) {
      toast.error(errorText(e));
    }
  }

  async function scan(apply: boolean) {
    setBusy(true);
    try {
      const r = await signalTemplateApi.scan(serverUId, apply);
      if (!r.IsSuccess) toast.error(r.Message ?? 'Обход не удался');
      else {
        setResult(r);
        if (r.Applied) onScanned();
      }
    } catch (e) {
      toast.error(errorText(e));
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="card template-order">
      <div className="card-toolbar">
        <select className="input select" value={serverUId} onChange={(e) => setServerUId(e.target.value)}>
          {servers.map((s) => (
            <option key={s.UId} value={s.UId}>
              {s.Name}
            </option>
          ))}
        </select>
        <span className="muted">Порядок шаблонов: новый узел заводит первый подходящий</span>
        <div className="header-actions">
          <button className="btn" disabled={busy || !order?.length} onClick={() => scan(false)}>
            Что изменится
          </button>
          <button className="btn btn-primary" disabled={busy || !order?.length} onClick={() => scan(true)}>
            <IconPlay /> Обойти сейчас
          </button>
        </div>
      </div>
      {order === null ? (
        <Skeleton />
      ) : order.length === 0 ? (
        <div className="empty">К серверу не применён ни один шаблон — отметьте сервер в форме шаблона.</div>
      ) : (
        <ol className="template-order-list">
          {order.map((uid, i) => (
            <li key={uid}>
              <span className="tag">{i + 1}</span>
              <span>{byUId.get(uid)?.Name ?? uid}</span>
              <span className="mono muted">{byUId.get(uid)?.Path}</span>
              <span className="template-order-moves">
                <button className="icon-btn" title="Выше" disabled={i === 0} onClick={() => move(i, -1)}>
                  ↑
                </button>
                <button className="icon-btn" title="Ниже" disabled={i === order.length - 1} onClick={() => move(i, 1)}>
                  ↓
                </button>
              </span>
            </li>
          ))}
        </ol>
      )}
      {result && (
        <Modal
          title={result.Applied ? 'Обход выполнен' : 'Что изменится'}
          subtitle={`${result.ServerName} · ${(result.ElapsedMs / 1000).toFixed(1)} с`}
          submitText={result.Applied ? 'Готово' : 'Применить'}
          busy={busy}
          className="modal-wide"
          onClose={() => setResult(null)}
          onSubmit={() => {
            if (result.Applied) setResult(null);
            else void scan(true);
          }}
        >
          <ScanTable result={result} />
        </Modal>
      )}
    </div>
  );
}

interface TemplateFormProps {
  initial: SignalTemplate;
  servers: OpcServer[];
  onClose: () => void;
  onSaved: () => void;
}

/** Попап шаблона: путь и маски, настройки сигнала, серверы, превью на сервере. */
function TemplateForm({ initial, servers, onClose, onSaved }: TemplateFormProps) {
  const toast = useToast();
  const [form, setForm] = useState(initial);
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [busy, setBusy] = useState(false);
  const [previewServer, setPreviewServer] = useState(initial.ServerUIds[0] ?? servers[0]?.UId ?? EMPTY_UID);
  const [preview, setPreview] = useState<ScanResult | null>(null);
  const [previewBusy, setPreviewBusy] = useState(false);
  const [example, setExample] = useState(false);
  const isNew = form.UId === EMPTY_UID;

  const setField = <K extends keyof SignalTemplate>(key: K, value: SignalTemplate[K]) =>
    setForm((f) => ({ ...f, [key]: value }));

  async function save() {
    setBusy(true);
    try {
      const r = await signalTemplateApi.save(form);
      if (r.IsSuccess) {
        toast.success(
          form.ServerUIds.length ? `«${form.Name}» сохранён — серверы обходятся в фоне` : `«${form.Name}» сохранён`,
        );
        onSaved();
      } else {
        setErrors(r.ValidationErrors ?? {});
        if (r.Message) toast.error(r.Message);
      }
    } catch (e) {
      toast.error(errorText(e));
    } finally {
      setBusy(false);
    }
  }

  async function runPreview() {
    setPreviewBusy(true);
    try {
      const r = await signalTemplateApi.preview(form, previewServer);
      setPreview(r);
      if (!r.IsSuccess) toast.error(r.Message ?? 'Превью не удалось');
    } catch (e) {
      toast.error(errorText(e));
    } finally {
      setPreviewBusy(false);
    }
  }

  async function adopt(rows: ScanRow[]) {
    try {
      await signalTemplateApi.adopt(form.UId, rows.map((x) => x.SignalUId!).filter(Boolean));
      toast.success(`Привязано сигналов: ${rows.length} — мнемокоды по шаблону после обхода`);
      await runPreview();
    } catch (e) {
      toast.error(errorText(e));
    }
  }

  function pickExample(node: OpcNode, path: string[]) {
    if (!node.IsVariable) return;
    setField('Path', path.join('/'));
    setExample(false);
  }

  function toggleServer(uid: string, on: boolean) {
    setField('ServerUIds', on ? [...form.ServerUIds, uid] : form.ServerUIds.filter((x) => x !== uid));
  }

  return (
    <Modal
      title={isNew ? 'Новый шаблон' : form.Name}
      subtitle={isNew ? 'Шаблоны сигналов' : `Изменение · сигналов ${form.SignalCount}`}
      submitText={isNew ? 'Создать' : 'Сохранить'}
      busy={busy}
      className="modal-wide"
      onClose={onClose}
      onSubmit={save}
    >
      <Field label="Название" required error={errors.Name}>
        <input
          className={inputClass(errors.Name)}
          autoFocus
          placeholder="Горелки печи"
          value={form.Name}
          onChange={(e) => setField('Name', e.target.value)}
        />
      </Field>

      <Field
        label="Путь"
        required
        error={errors.Path}
        hint="BrowseName от Objects через /: литерал, * — любые символы, {имя} — захват, {имя:A*|B*} — захват с фильтром"
      >
        <input
          className={inputClass(errors.Path, 'mono')}
          placeholder="Furnaces/WBF_Zone{zone}_Burner{burner}/{sig}"
          value={form.Path}
          onChange={(e) => setField('Path', e.target.value)}
        />
      </Field>
      <div className="conn-check">
        <button
          type="button"
          className="btn"
          disabled={previewServer === EMPTY_UID}
          onClick={() => setExample((x) => !x)}
        >
          {example ? 'Скрыть узлы сервера' : 'Взять путь из примера'}
        </button>
        {example && <NodeBrowser serverUId={previewServer} selected="" onPick={pickExample} />}
      </div>

      <Field label="Маска мнемокода" error={errors.MnemoMask} hint="Уровни через точку; пусто — путь узла через точку">
          <input
            className={inputClass(errors.MnemoMask, 'mono')}
            placeholder="WBF.ZONE{zone}.BURNER{burner}.{sig}"
            value={form.MnemoMask ?? ''}
            onChange={(e) => setField('MnemoMask', e.target.value)}
          />
        </Field>
      <Field
        label="Описание"
        error={errors.NameMask}
        hint="По описанию на уровень мнемокода через / (// — сам знак): уровни, последнее — сигнал; пустой сегмент — уровень не описывается. В описании сигнала — {@description} и {@display} с сервера, цепочка {@description|@display} — первое непустое. Описание ложится на новые уровни и на те, что не переименованы вручную"
      >
        <input
          className={inputClass(errors.NameMask)}
          placeholder="Печь / Линия {line} / Зона {zone} / Горелка {burner} / {@description|@display}"
          value={form.NameMask ?? ''}
          onChange={(e) => setField('NameMask', e.target.value)}
        />
      </Field>

      <div className="field-row">
        <Field label="Типы значений" error={errors.DataTypes} hint="Через запятую; пусто — любой">
          <input
            className={inputClass(errors.DataTypes, 'mono')}
            value={form.DataTypes ?? ''}
            onChange={(e) => setField('DataTypes', e.target.value)}
          />
        </Field>
        <Field label="Исключить" error={errors.Exclude} hint="Маски имени переменной через ;">
          <input
            className={inputClass(errors.Exclude, 'mono')}
            placeholder="*_Diag;Spare*"
            value={form.Exclude ?? ''}
            onChange={(e) => setField('Exclude', e.target.value)}
          />
        </Field>
      </div>

      <div className="field-row">
        <Field label="Период" required error={errors.Period}>
          <select
            className={inputClass(errors.Period, 'select')}
            value={form.PeriodFromNode ? 'node' : 'fixed'}
            onChange={(e) => setField('PeriodFromNode', e.target.value === 'node')}
          >
            <option value="node">Из узла (MinimumSamplingInterval)</option>
            <option value="fixed">Фиксированный</option>
          </select>
        </Field>
        <Field label={form.PeriodFromNode ? 'Если узел не сообщает' : 'Значение'} required error={errors.Period}>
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

      <Field label="Серверы" error={errors.ServerUIds} hint="Модуль обходит отмеченные серверы по таймеру и после сохранения">
        <div className="template-servers">
          {servers.length === 0 && <span className="muted">Серверов нет</span>}
          {servers.map((s) => (
            <label key={s.UId} className="template-server">
              <input
                type="checkbox"
                checked={form.ServerUIds.includes(s.UId)}
                onChange={(e) => toggleServer(s.UId, e.target.checked)}
              />
              {s.Name}
            </label>
          ))}
        </div>
      </Field>

      <div className="conn-check">
        <div className="template-preview-bar">
          <select className="input select" value={previewServer} onChange={(e) => setPreviewServer(e.target.value)}>
            {servers.map((s) => (
              <option key={s.UId} value={s.UId}>
                {s.Name}
              </option>
            ))}
          </select>
          <button type="button" className="btn" disabled={previewBusy || previewServer === EMPTY_UID} onClick={runPreview}>
            {previewBusy ? 'Обход…' : 'Превью'}
          </button>
          <span className="muted">Ничего не пишет; другие шаблоны сервера не учитываются</span>
        </div>
        {preview?.IsSuccess && <ScanTable result={preview} onAdopt={isNew ? undefined : adopt} />}
      </div>
    </Modal>
  );
}

interface ScanTableProps {
  result: ScanResult;
  /** Привязать ручные сигналы к шаблону; нет — кнопки нет. */
  onAdopt?: (rows: ScanRow[]) => void;
}

/** Итог обхода: счётчики по статусам, отбор, строки. */
function ScanTable({ result, onAdopt }: ScanTableProps) {
  const [status, setStatus] = useState<ScanStatus | null>(null);

  const counts = useMemo(() => {
    const m = new Map<ScanStatus, number>();
    for (const r of result.Rows) m.set(r.Status, (m.get(r.Status) ?? 0) + 1);
    return m;
  }, [result]);

  const rows = status === null ? result.Rows : result.Rows.filter((x) => x.Status === status);
  const manual = result.Rows.filter((x) => x.Status === ScanStatus.Manual);

  if (result.Rows.length === 0) return <div className="muted">Под шаблон не попал ни один узел.</div>;

  const levels = result.Levels ?? [];

  return (
    <div className="scan">
      <div className="scan-counts">
        <button type="button" className={`scan-count${status === null ? ' active' : ''}`} onClick={() => setStatus(null)}>
          все <b>{result.Rows.length}</b>
        </button>
        {[...counts.entries()]
          .sort((a, b) => a[0] - b[0])
          .map(([s, n]) => (
            <button
              type="button"
              key={s}
              className={`scan-count scan-${STATUS[s].kind}${status === s ? ' active' : ''}`}
              onClick={() => setStatus(status === s ? null : s)}
            >
              {STATUS[s].label} <b>{n}</b>
            </button>
          ))}
        {onAdopt && manual.length > 0 && (
          <button type="button" className="btn" onClick={() => onAdopt(manual)}>
            Привязать ручные ({manual.length})
          </button>
        )}
      </div>
      <div className="table-scroll scan-table">
        <table className="table">
          <thead>
            <tr>
              <th className="shrink">Статус</th>
              <th>Мнемокод</th>
              <th>Описание</th>
              <th className="shrink">Период</th>
              <th>Узел</th>
            </tr>
          </thead>
          <tbody>
            {rows.slice(0, ROW_LIMIT).map((r, i) => (
              <tr key={`${r.Address}-${r.TemplateUId}-${i}`}>
                <td className="shrink">
                  <span className={`scan-status scan-${STATUS[r.Status].kind}`}>{STATUS[r.Status].label}</span>
                </td>
                <td className="mono">{r.MnemoCode}</td>
                <td>
                  {r.Name === r.MnemoCode ? <span className="muted">—</span> : r.Name}
                  {r.Note && <div className="field-hint">{r.Note}</div>}
                </td>
                <td className="shrink nowrap">{periodLabel(r.Period)}</td>
                <td className="mono muted">{r.Path ?? r.Address}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {levels.length > 0 && (
        <details className="scan-levels">
          <summary>Описания уровней: {levels.length}</summary>
          <table className="table">
            <tbody>
              {levels.slice(0, ROW_LIMIT).map((l) => (
                <tr key={l.MnemoCode}>
                  <td className="mono">{l.MnemoCode}</td>
                  <td>{l.Name}</td>
                  <td className="muted">{l.OldName === null ? 'новый уровень' : `было: ${l.OldName}`}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </details>
      )}
      {rows.length > ROW_LIMIT && (
        <div className="muted">
          Показаны первые {ROW_LIMIT} из {rows.length}.
        </div>
      )}
    </div>
  );
}
