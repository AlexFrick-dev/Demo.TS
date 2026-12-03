import { useCallback, useDeferredValue, useEffect, useMemo, useState } from 'react';
import { EMPTY_UID, errorText } from '../api/client';
import { grafanaApi, nodeOf, signalsDashboardUrl, type GrafanaSettings } from '../api/grafana';
import { mnemoLevelApi, type MnemoLevel } from '../api/mnemoLevel';
import { opcServerApi, type OpcServer } from '../api/opcServer';
import { LEVEL_SEPARATOR, periodLabel, signalApi, type Signal } from '../api/signal';
import { SignalFields } from './SignalForm';
import { SignalAddressMode } from './SignalAddressMode';
import { IconActivity, IconChevron, IconFolder, IconPencil } from '../ui/icons';
import { GrafanaLink as ChartLink } from '../ui/grafana';
import { Field, Modal } from '../ui/Modal';
import { inputClass, ReferencePage } from '../ui/ReferencePage';
import { useToast } from '../ui/toast';

export function SignalPage() {
  // Выбранный узел дерева — префикс мнемокода; null — все сигналы; undefined — ничего не выбрано.
  const [node, setNode] = useState<string | null | undefined>(undefined);

  // Выбранный сервер OPC UA (ПЛК); null — все серверы.
  const [server, setServer] = useState<string | null>(null);

  // Таблица строится по отложенным значениям: дерево откликается сразу, большой список рисуется в фоне под загрузчиком.
  const shownNode = useDeferredValue(node);
  const shownServer = useDeferredValue(server);
  const pending = shownNode !== node || shownServer !== server;

  const filter = useCallback(
    (x: Signal) =>
      (!shownServer || x.OpcServerUId === shownServer) && (!shownNode || x.MnemoCode.startsWith(shownNode + LEVEL_SEPARATOR)),
    [shownNode, shownServer],
  );

  // Без адреса Grafana в настройках модуля ссылок нет
  const [grafana, setGrafana] = useState<GrafanaSettings | null>(null);
  useEffect(() => {
    grafanaApi
      .settings()
      .then((s) => setGrafana(s.Url ? s : null))
      .catch(() => setGrafana(null));
  }, []);

  // Русские названия уровней дерева по пути; недостающие уровни заводит сохранение сигнала
  const toast = useToast();
  const [levels, setLevels] = useState<Map<string, MnemoLevel>>(() => new Map());
  const loadLevels = useCallback(async () => {
    try {
      const list = await mnemoLevelApi.list();
      const current = new Map(list.map((x) => [x.MnemoCode, x]));
      setLevels(current);
      return current;
    } catch (e) {
      toast.error(errorText(e));
      return null;
    }
  }, [toast]);
  useEffect(() => {
    void loadLevels();
  }, [loadLevels]);

  // Переименовываемый узел дерева
  const [renaming, setRenaming] = useState<MnemoLevel | null>(null);

  async function openRename(path: string) {
    const current = await loadLevels();
    if (!current) return;
    const level = current.get(path);
    if (!level) {
      toast.error(`Уровень ${path} не найден`);
      return;
    }
    setRenaming(level);
  }

  // Режим адресов: таблица сигналов и узлы сервера рядом, без попапа
  const [addressing, setAddressing] = useState(false);
  if (addressing) return <SignalAddressMode node={node} onDone={() => setAddressing(false)} />;

  return (
    <>
      <ReferencePage<Signal, OpcServer[]>
        actions={
          <button className="btn" onClick={() => setAddressing(true)}>
            <IconActivity /> Задать адреса
          </button>
        }
        api={signalApi}
        title="Сигналы"
        subtitle="Узлы серверов OPC UA, которые опрашивает Telegraf. Точка в мнемокоде разделяет уровни дерева."
        icon={<IconActivity size={22} />}
        noun="сигнал"
        gender="m"
        newTitle="Новый сигнал"
        emptyHint="Добавьте первый — например, FURNACE.Z1.TEMP1_C."
        loadExtra={opcServerApi.list}
        addBlockedReason={(servers) => (servers.length === 0 ? 'Сначала заведите сервер OPC UA.' : null)}
        emptyItem={() => ({
          UId: EMPTY_UID,
          Code: null,
          MnemoCode: node ? node + LEVEL_SEPARATOR : '',
          Name: '',
          OpcServerUId: EMPTY_UID,
          OpcServerName: null,
          Address: '',
          Period: 1000,
        })}
        sort={(a, b) => a.MnemoCode.localeCompare(b.MnemoCode)}
        filter={filter}
        placeholder={
          pending ? (
            <div className="empty">
              <span className="spinner" />
              <div>Загрузка сигналов…</div>
            </div>
          ) : (
          shownNode === undefined && (
            <div className="empty">
              <div className="empty-title">Выберите узел дерева</div>
              <div>Или «Все сигналы», или найдите сигнал поиском.</div>
            </div>
          ))
        }
        aside={(items) => (
          <SignalTree
            items={server ? items.filter((x) => x.OpcServerUId === server) : items}
            servers={serversOf(items)}
            server={server}
            onServer={setServer}
            selected={node} onSelect={setNode} grafana={grafana} levels={levels} onRename={(path) => void openRename(path)}
          />
        )}
        searchBy={(x) => [x.Code, x.MnemoCode, x.Name, x.Address, x.OpcServerName]}
        nameOf={(x) => x.MnemoCode}
        captionOf={(x) => `ключ ряда ${x.Code}`}
        splitClassName="split-signals"
        columns={[
          { header: 'Ключ', numeric: true, shrink: true, className: 'code', render: (x) => x.Code },
          { header: 'Мнемокод', shrink: true, render: (x) => <MnemoCode value={x.MnemoCode} /> },
          { header: 'Описание', render: (x) => <SignalDescription signal={x} /> },
          ...(grafana
            ? [{ header: 'Grafana', shrink: true, render: (x: Signal) => <GrafanaLink grafana={grafana} node={nodeOf(x.MnemoCode)} codes={[x.Code ?? 0]} /> }]
            : []),
        ]}
        tableClassName="table-signals"
        renderForm={({ form, setField, errors, extra, isNew }) => (
          <SignalFields form={form} setField={setField} errors={errors} servers={extra} isNew={isNew} />
        )}
      />
      {renaming && (
        <RenameLevel
          level={renaming}
          onClose={() => setRenaming(null)}
          onSaved={() => {
            setRenaming(null);
            void loadLevels();
          }}
        />
      )}
    </>
  );
}

/** Попап названия уровня мнемокода: путь не меняется, только русское название. */
function RenameLevel({ level, onClose, onSaved }: { level: MnemoLevel; onClose: () => void; onSaved: () => void }) {
  const toast = useToast();
  const path = level.MnemoCode;
  const segment = path.slice(path.lastIndexOf(LEVEL_SEPARATOR) + 1);
  const [name, setName] = useState(level.Name !== segment ? level.Name : '');
  const [error, setError] = useState<string>();
  const [busy, setBusy] = useState(false);

  async function save() {
    setBusy(true);
    try {
      const result = await mnemoLevelApi.save({ UId: level.UId, MnemoCode: path, Name: name });
      if (result.IsSuccess) {
        toast.success(`«${path}» — ${name}`);
        onSaved();
      } else {
        setError(result.ValidationErrors?.Name ?? result.ValidationErrors?.MnemoCode ?? result.Message ?? undefined);
      }
    } catch (e) {
      toast.error(errorText(e));
    } finally {
      setBusy(false);
    }
  }

  return (
    <Modal title="Название уровня" subtitle={path} submitText="Сохранить" busy={busy} onClose={onClose} onSubmit={save}>
      <Field label="Название" required error={error} hint="Подпись уровня в дереве и в Grafana: «Зона 1», «Прошивной стан»">
        <input className={inputClass(error)} autoFocus placeholder={segment} value={name} onChange={(e) => setName(e.target.value)} />
      </Field>
    </Modal>
  );
}

/** Мнемокод в строке таблицы: путь приглушён, последний уровень выделен. */
function MnemoCode({ value }: { value: string }) {
  const cut = value.lastIndexOf(LEVEL_SEPARATOR) + 1;
  return (
    <span className="mono trim-start" title={value}>
      <span dir="ltr">
        <span className="muted">{value.slice(0, cut)}</span>
        <strong>{value.slice(cut)}</strong>
      </span>
    </span>
  );
}

/** Описание сигнала и справа данные OPC: сервер, адрес, период — только если целиком влезают в строку. */
function SignalDescription({ signal: x }: { signal: Signal }) {
  return (
    <div className="signal-desc">
      {x.Name === x.MnemoCode ? <span className="muted">—</span> : <span className="nowrap">{x.Name}</span>}
      <span className="signal-opc">
        <span className="signal-opc-fit">
          <span className="signal-link">
            <span className="nowrap">{x.OpcServerName}</span>
            <span className="mono nowrap">{x.Address}</span>
            <span className="muted nowrap">{periodLabel(x.Period)}</span>
            {x.TemplateName && (
              <span className="linked-badge nowrap" title="Заведён шаблоном">
                {x.TemplateName}
              </span>
            )}
          </span>
        </span>
      </span>
    </div>
  );
}

/** Иконка-ссылка на дашборд рядов: узел и отмеченные сигналы. */
function GrafanaLink({ grafana, node, codes = [] }: { grafana: GrafanaSettings; node: string | null; codes?: number[] }) {
  if (!node) return null;
  return (
    <ChartLink
      url={signalsDashboardUrl(grafana, node, codes)}
      title={codes.length ? `Сигнал ${codes.join(', ')}: узел ${node}` : `Узел ${node}`}
    />
  );
}

interface TreeNode {
  /** Префикс мнемокода — путь узла. */
  path: string;
  label: string;
  /** Сигналов во всём поддереве. */
  count: number;
  /** Сигналов прямо в узле — без поддерева: узел дашборда рядов. */
  direct: number;
  children: TreeNode[];
}

/** Дерево уровней мнемокода: узлы — префиксы, листья-сигналы в дерево не попадают. */
function buildTree(items: Signal[]): TreeNode[] {
  const root: TreeNode = { path: '', label: '', count: 0, direct: 0, children: [] };
  for (const item of items) {
    const levels = item.MnemoCode.split(LEVEL_SEPARATOR).slice(0, -1);
    let current = root;
    let path = '';
    for (const level of levels) {
      path = path ? path + LEVEL_SEPARATOR + level : level;
      let child = current.children.find((c) => c.label === level);
      if (!child) {
        child = { path, label: level, count: 0, direct: 0, children: [] };
        current.children.push(child);
      }
      child.count++;
      current = child;
    }
    current.direct++;
  }
  const sort = (nodes: TreeNode[]) => {
    nodes.sort((a, b) => a.label.localeCompare(b.label));
    nodes.forEach((n) => sort(n.children));
  };
  sort(root.children);
  return root.children;
}

/** Серверы OPC UA, на которых есть сигналы, по имени. */
function serversOf(items: Signal[]) {
  const map = new Map<string, string>();
  for (const x of items) map.set(x.OpcServerUId, x.OpcServerName ?? x.OpcServerUId);
  return [...map].map(([uid, name]) => ({ uid, name })).sort((a, b) => a.name.localeCompare(b.name));
}

interface SignalTreeProps {
  items: Signal[];
  servers: { uid: string; name: string }[];
  /** Фильтр по серверу; null — все. */
  server: string | null;
  onServer: (uid: string | null) => void;
  selected: string | null | undefined;
  onSelect: (path: string | null) => void;
  grafana: GrafanaSettings | null;
  /** Названия уровней по пути. */
  levels: Map<string, MnemoLevel>;
  onRename: (path: string) => void;
}

function SignalTree({ items, servers, server, onServer, selected, onSelect, grafana, levels, onRename }: SignalTreeProps) {
  const tree = useMemo(() => buildTree(items), [items]);
  // Раскрытые узлы; по умолчанию дерево свёрнуто.
  const [expanded, setExpanded] = useState<Set<string>>(() => new Set());

  function toggle(path: string) {
    setExpanded((set) => {
      const next = new Set(set);
      if (!next.delete(path)) next.add(path);
      return next;
    });
  }

  function render(nodes: TreeNode[], depth: number) {
    return nodes.map((n) => {
      const open = expanded.has(n.path);
      return (
        <div key={n.path}>
          <div
            className={`tree-node${selected === n.path ? ' active' : ''}`}
            style={{ paddingLeft: 8 + depth * 16 }}
            onClick={() => onSelect(n.path)}
          >
            <button
              type="button"
              className={`tree-toggle${n.children.length === 0 ? ' hidden' : ''}${open ? ' open' : ''}`}
              onClick={(e) => {
                e.stopPropagation();
                toggle(n.path);
              }}
              aria-label={open ? 'Свернуть' : 'Развернуть'}
            >
              <IconChevron size={14} />
            </button>
            <IconFolder size={14} />
            <TreeLabel segment={n.label} name={levels.get(n.path)?.Name} />
            <span className="tree-count">{n.count}</span>
            <button
              type="button"
              className="icon-btn"
              title="Название уровня"
              onClick={(e) => {
                e.stopPropagation();
                onRename(n.path);
              }}
            >
              <IconPencil size={14} />
            </button>
            {grafana && n.direct > 0 && <GrafanaLink grafana={grafana} node={n.path} />}
          </div>
          {open && render(n.children, depth + 1)}
        </div>
      );
    });
  }

  return (
    <div className="card tree">
      {servers.length > 0 && (
        <div className="tree-filter">
          <select className="input select" value={server ?? ''} onChange={(e) => onServer(e.target.value || null)}>
            <option value="">Все ПЛК</option>
            {servers.map((s) => (
              <option key={s.uid} value={s.uid}>
                {s.name}
              </option>
            ))}
          </select>
        </div>
      )}
      <div
        className={`tree-node${selected === null ? ' active' : ''}`}
        style={{ paddingLeft: 8 }}
        onClick={() => onSelect(null)}
      >
        <span className="tree-toggle hidden" />
        <IconActivity size={14} />
        <span className="tree-label">Все сигналы</span>
        <span className="tree-count">{items.length}</span>
      </div>
      {render(tree, 0)}
    </div>
  );
}

/** Подпись узла дерева: русское название и сегмент мнемокода; не названный уровень — только сегмент. */
function TreeLabel({ segment, name }: { segment: string; name: string | undefined }) {
  const named = name && name !== segment;
  return (
    <span className="tree-label" title={segment}>
      {named ? (
        <>
          {name} <span className="tree-code">{segment}</span>
        </>
      ) : (
        <span className="tree-unnamed">{segment}</span>
      )}
    </span>
  );
}
