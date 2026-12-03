import { useCallback, useEffect, useMemo, useState } from 'react';
import { EMPTY_UID, errorText } from '../api/client';
import { nodeOf } from '../api/grafana';
import { opcServerApi, type OpcNode, type OpcServer } from '../api/opcServer';
import { LEVEL_SEPARATOR, periodLabel, SIGNAL_PERIODS, signalApi, type Signal } from '../api/signal';
import { matches, pluralRecords, Skeleton } from '../ui/common';
import { IconCheck, IconPlus, IconSearch } from '../ui/icons';
import { PageHeader } from '../ui/Layout';
import { Modal } from '../ui/Modal';
import { useToast } from '../ui/toast';
import { mnemoFromPath, NodeBrowser } from './NodeBrowser';
import { SignalFields } from './SignalForm';

/** Строк в таблице без отбора: 10 000 сигналов разом браузер рисует медленно. */
const ROW_LIMIT = 300;

interface SignalAddressModeProps {
  /** Узел дерева сигналов, выбранный на странице: отбор таблицы. null или undefined — все. */
  node: string | null | undefined;
  onDone: () => void;
}

/** Адрес из NodeId без пространства имён: nsu=…;s=Stands.X.Y → Stands.X.Y. */
function shortAddress(address: string) {
  const i = address.lastIndexOf(';s=');
  return i < 0 ? address : address.slice(i + 3);
}

/** Режим адресов: слева сигналы с периодом, справа узлы сервера OPC UA. */
export function SignalAddressMode({ node, onDone }: SignalAddressModeProps) {
  const toast = useToast();
  const [signals, setSignals] = useState<Signal[] | null>(null);
  const [servers, setServers] = useState<OpcServer[]>([]);
  const [query, setQuery] = useState('');
  const [current, setCurrent] = useState<string | null>(null);
  const [serverUId, setServerUId] = useState<string | null>(null);
  const [chosen, setChosen] = useState<OpcNode | null>(null);
  // BrowseName от Objects до выбранного узла — подсказка мнемокода нового сигнала
  const [chosenPath, setChosenPath] = useState<string[]>([]);
  const [busy, setBusy] = useState(false);

  // Новый сигнал из выбранного узла — тот же попап, что у «Добавить»
  const [draft, setDraft] = useState<Signal | null>(null);
  const [draftErrors, setDraftErrors] = useState<Record<string, string>>({});

  const load = useCallback(async () => {
    try {
      const [list, srv] = await Promise.all([signalApi.list(), opcServerApi.list()]);
      setSignals([...list].sort((a, b) => a.MnemoCode.localeCompare(b.MnemoCode)));
      setServers(srv);
    } catch (e) {
      setSignals([]);
      toast.error(errorText(e));
    }
  }, [toast]);

  useEffect(() => {
    void load();
  }, [load]);

  const filtered = useMemo(
    () =>
      signals?.filter(
        (x) => (!node || x.MnemoCode.startsWith(node + LEVEL_SEPARATOR)) && matches(query, x.MnemoCode, x.Name, x.Address),
      ) ?? null,
    [signals, node, query],
  );
  const shown = filtered?.slice(0, ROW_LIMIT) ?? null;

  const selected = signals?.find((x) => x.UId === current) ?? null;

  // Сервер дерева — сервер выбранного сигнала; без сигнала — первый
  useEffect(() => {
    if (selected) setServerUId(selected.OpcServerUId);
    else if (!serverUId && servers.length) setServerUId(servers[0].UId);
    // Только при смене сигнала или списка серверов: ручной выбор сервера не сбрасывается
  }, [selected?.UId, servers]);

  // Адреса других сигналов этого сервера — метка «занят»
  const used = useMemo(() => {
    const map = new Map<string, string>();
    for (const s of signals ?? []) if (s.OpcServerUId === serverUId && s.UId !== current) map.set(s.Address, s.MnemoCode);
    return map;
  }, [signals, serverUId, current]);

  // На узел уже ссылается сигнал — создавать второй нельзя
  const taken = !!chosen && (used.has(chosen.NodeId) || (selected?.OpcServerUId === serverUId && selected?.Address === chosen.NodeId));

  function startCreate() {
    if (!chosen || !serverUId) return;
    // Уровень мнемокода: выбранного в таблице сигнала, иначе узел дерева страницы, иначе — путь узла сервера
    const level = (selected && nodeOf(selected.MnemoCode)) || node;
    const tail = mnemoFromPath([chosen.BrowseName]);
    setDraft({
      UId: EMPTY_UID,
      Code: null,
      MnemoCode: level ? level + LEVEL_SEPARATOR + tail : mnemoFromPath(chosenPath),
      Name: chosen.DisplayName || chosen.BrowseName,
      OpcServerUId: serverUId,
      OpcServerName: null,
      Address: chosen.NodeId,
      Period: 1000,
    });
    setDraftErrors({});
  }

  async function create() {
    if (!draft) return;
    setBusy(true);
    try {
      const result = await signalApi.save(draft);
      if (!result.IsSuccess) {
        setDraftErrors(result.ValidationErrors ?? {});
        if (result.Message) toast.error(result.Message);
        return;
      }
      toast.success(`«${draft.MnemoCode}» создан`);
      setDraft(null);
      await load();
      setCurrent(result.UId);
      setChosen(null);
    } catch (e) {
      toast.error(errorText(e));
    } finally {
      setBusy(false);
    }
  }

  function select(x: Signal) {
    setCurrent(x.UId);
    setChosen(null);
  }

  async function save(dto: Signal, done: string) {
    setBusy(true);
    try {
      const result = await signalApi.save(dto);
      if (!result.IsSuccess) {
        const errors = result.ValidationErrors ?? {};
        toast.error(errors.Address ?? errors.Period ?? errors.OpcServerUId ?? Object.values(errors)[0] ?? result.Message ?? 'Не удалось сохранить');
        return false;
      }
      toast.success(done);
      await load();
      return true;
    } catch (e) {
      toast.error(errorText(e));
      return false;
    } finally {
      setBusy(false);
    }
  }

  async function apply(target: Signal | null = selected, picked: OpcNode | null = chosen) {
    if (!target || !picked || !serverUId) return;
    if (!(await save({ ...target, OpcServerUId: serverUId, Address: picked.NodeId }, `${target.MnemoCode} → ${shortAddress(picked.NodeId)}`)))
      return;

    // Дальше — следующий сигнал таблицы
    const list = shown ?? [];
    const next = list[list.findIndex((x) => x.UId === target.UId) + 1];
    setCurrent(next?.UId ?? target.UId);
    setChosen(null);
  }

  function changePeriod(x: Signal, period: number) {
    void save({ ...x, Period: period }, `${x.MnemoCode}: период ${periodLabel(period)}`);
  }

  return (
    <>
      <PageHeader
        section="Справочники"
        title="Сигналы"
        subtitle="Режим адресов: выберите сигнал слева и узел сервера справа. Период меняется прямо в таблице."
        actions={
          <div className="header-actions">
            <button className="btn btn-primary" disabled={!selected || !chosen || busy} onClick={() => void apply()}>
              <IconCheck /> Задать адрес
            </button>
            <button
              className="btn"
              disabled={!chosen || taken || busy}
              title={taken ? 'На этот узел уже ссылается сигнал' : !chosen ? 'Выберите переменную в дереве сервера' : undefined}
              onClick={startCreate}
            >
              <IconPlus /> Создать сигнал
            </button>
            <button className="btn" onClick={onDone}>
              Готово
            </button>
          </div>
        }
      />

      <div className="split split-address">
        <div className="card">
          <div className="card-toolbar">
            <div className="search">
              <IconSearch />
              <input className="input" placeholder="Поиск" value={query} onChange={(e) => setQuery(e.target.value)} />
            </div>
            <span className="count">
              {node && (
                <>
                  узел <span className="mono">{node}</span> ·{' '}
                </>
              )}
              {filtered && pluralRecords(filtered.length)}
              {filtered && filtered.length > ROW_LIMIT && ` · показаны первые ${ROW_LIMIT}`}
            </span>
          </div>

          {shown === null ? (
            <Skeleton />
          ) : shown.length === 0 ? (
            <div className="empty">
              <div className="empty-title">Ничего не найдено</div>
            </div>
          ) : (
            <table className="table">
              <thead>
                <tr>
                  <th>Сигнал</th>
                  <th>Период</th>
                  <th>Адрес</th>
                </tr>
              </thead>
              <tbody>
                {shown.map((x) => (
                  <tr key={x.UId} className={`selectable${x.UId === current ? ' selected' : ''}`} onClick={() => select(x)}>
                    <td>
                      <div>{x.Name && x.Name !== x.MnemoCode ? x.Name : x.MnemoCode}</div>
                      <div className="mono muted">{x.MnemoCode}</div>
                    </td>
                    <td onClick={(e) => e.stopPropagation()}>
                      <select
                        className="input select period-select"
                        value={x.Period}
                        disabled={busy}
                        onChange={(e) => changePeriod(x, Number(e.target.value))}
                      >
                        {SIGNAL_PERIODS.map((p) => (
                          <option key={p} value={p}>
                            {periodLabel(p)}
                          </option>
                        ))}
                      </select>
                    </td>
                    <td className="mono" title={x.Address}>
                      {shortAddress(x.Address)}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </div>

        <div className="card picker address-panel">
          <div className="card-toolbar">
            <select className="input select" value={serverUId ?? ''} onChange={(e) => setServerUId(e.target.value)}>
              {servers.map((s) => (
                <option key={s.UId} value={s.UId}>
                  {s.Name}
                </option>
              ))}
            </select>
          </div>
          {serverUId ? (
            <NodeBrowser
              key={serverUId}
              serverUId={serverUId}
              selected={chosen?.NodeId ?? ''}
              current={selected && selected.OpcServerUId === serverUId ? selected.Address : undefined}
              used={used}
              onPick={(n, path) => {
                setChosen(n);
                setChosenPath(path);
              }}
              onActivate={(n) => {
                setChosen(n);
                void apply(selected, n);
              }}
            />
          ) : (
            <div className="empty">
              <div className="empty-title">Нет серверов OPC UA</div>
            </div>
          )}
          <div className="picker-hint">
            {selected ? 'Двойной клик по узлу — задать адрес сразу' : 'Выберите сигнал в таблице'}
          </div>
        </div>
      </div>
      {draft && (
        <Modal
          title="Новый сигнал"
          subtitle={`Из узла сервера · ${shortAddress(draft.Address)}`}
          submitText="Создать"
          busy={busy}
          onClose={() => setDraft(null)}
          onSubmit={() => void create()}
        >
          <SignalFields
            form={draft}
            setField={(key, value) => setDraft((d) => (d ? { ...d, [key]: value } : d))}
            errors={draftErrors}
            servers={servers}
            isNew
          />
        </Modal>
      )}
    </>
  );
}
