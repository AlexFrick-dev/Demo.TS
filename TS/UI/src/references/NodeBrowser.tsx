import { useCallback, useEffect, useState } from 'react';
import { errorText } from '../api/client';
import { opcServerApi, type OpcNode } from '../api/opcServer';
import { signalApi, type Signal } from '../api/signal';
import { IconActivity, IconAlert, IconCheck, IconChevron, IconFolder, IconPlay } from '../ui/icons';

/** Дети узла: загружаются, загружены или ошибка. */
type Children = { state: 'loading' } | { state: 'error'; message: string } | { state: 'done'; nodes: OpcNode[] };

/** Разовое чтение переменной: идёт, прочитано, ошибка. */
type Reading = { state: 'busy' } | { state: 'done'; ok: boolean; text: string };

/** Ключ корня — папка Objects. */
const ROOT = '';

interface NodeBrowserProps {
  serverUId: string;
  /** Выбранный адрес — подсветка узла и уровней на пути к нему. */
  selected: string;
  /** path — BrowseName от Objects до узла включительно. */
  onPick: (node: OpcNode, path: string[]) => void;
  /** Текущий адрес сигнала — своя подсветка и метка «текущий». */
  current?: string;
  /** Адреса других сигналов этого сервера: NodeId → мнемокод — метка «занят». */
  used?: Map<string, string>;
  /** Двойной клик по переменной. */
  onActivate?: (node: OpcNode) => void;
}

/**
 * Лежит ли узел на пути к адресу: у сервера строковые NodeId папок — префиксы адресов
 * (s=Stands → s=Stands.Sizer_Stand11 → s=Stands.Sizer_Stand11.HydroPressure). Дерево само не раскрывается:
 * подсвечивается узел открытого уровня, следующий — когда пользователь раскроет этот.
 */
function onPath(nodeId: string, address: string | undefined) {
  return !!address && (address === nodeId || address.startsWith(nodeId + '.'));
}

/** Адресное пространство сервера с ленивым раскрытием; раскрыть можно узел с детьми (и переменную-структуру), выбрать — скалярную переменную. */
export function NodeBrowser({ serverUId, selected, onPick, current, used, onActivate }: NodeBrowserProps) {
  const [children, setChildren] = useState<Map<string, Children>>(() => new Map());
  const [expanded, setExpanded] = useState<Set<string>>(() => new Set());
  const [readings, setReadings] = useState<Map<string, Reading>>(() => new Map());

  async function read(nodeId: string) {
    setReadings((m) => new Map(m).set(nodeId, { state: 'busy' }));
    let result: Reading;
    try {
      // Читается по серверу и адресу — сохранять сигнал не нужно
      const r = await signalApi.checkTag({ OpcServerUId: serverUId, Address: nodeId } as Signal);
      const time = r.SourceTimestamp && new Date(r.SourceTimestamp).toLocaleTimeString();
      const text = r.IsSuccess
        ? [r.Value ?? 'нет значения', r.Status, time, `${r.ElapsedMs} мс`].filter(Boolean).join(' · ')
        : [r.Message ?? 'Нет ответа', r.Value].filter(Boolean).join(' · ');
      result = { state: 'done', ok: r.IsSuccess, text };
    } catch (e) {
      result = { state: 'done', ok: false, text: errorText(e) };
    }
    setReadings((m) => new Map(m).set(nodeId, result));
  }

  const load = useCallback(
    async (nodeId: string) => {
      setChildren((m) => new Map(m).set(nodeId, { state: 'loading' }));
      let result: Children;
      try {
        const r = await opcServerApi.browse(serverUId, nodeId || undefined);
        result = r.IsSuccess ? { state: 'done', nodes: r.Nodes } : { state: 'error', message: r.Message ?? 'Нет ответа' };
      } catch (e) {
        result = { state: 'error', message: errorText(e) };
      }
      setChildren((m) => new Map(m).set(nodeId, result));
    },
    [serverUId],
  );

  // Другой сервер — дерево заново
  useEffect(() => {
    setChildren(new Map());
    setExpanded(new Set());
    setReadings(new Map());
    void load(ROOT);
  }, [load]);

  function toggle(nodeId: string) {
    const open = !expanded.has(nodeId);
    setExpanded((set) => {
      const next = new Set(set);
      if (open) next.add(nodeId);
      else next.delete(nodeId);
      return next;
    });
    const state = children.get(nodeId)?.state;
    if (open && (state === undefined || state === 'error')) void load(nodeId);
  }

  function render(nodeId: string, path: string[], depth: number) {
    const c = children.get(nodeId);
    const pad = { paddingLeft: 8 + depth * 16 };
    if (!c || c.state === 'loading')
      return (
        <div className="tree-node muted" style={pad}>
          Загрузка…
        </div>
      );
    if (c.state === 'error')
      return (
        <div className="tree-node browse-error" style={pad} onClick={() => void load(nodeId)} title="Повторить">
          <IconAlert size={14} /> {c.message}
        </div>
      );
    if (c.nodes.length === 0)
      return (
        <div className="tree-node muted" style={pad}>
          Пусто
        </div>
      );

    return c.nodes.map((n) => {
      const nodePath = [...path, n.BrowseName];
      const open = expanded.has(n.NodeId);
      const owner = used?.get(n.NodeId);
      const cls = n.IsVariable
        ? [selected === n.NodeId && ' active', current === n.NodeId && ' linked', ' tree-leaf'].filter(Boolean).join('')
        : [onPath(n.NodeId, selected) && ' on-path', onPath(n.NodeId, current) && ' linked-path'].filter(Boolean).join('');
      return (
        <div key={n.NodeId}>
          <div
            className={`tree-node${cls}`}
            style={pad}
            title={n.NodeId}
            onClick={() => (n.IsVariable ? onPick(n, nodePath) : n.HasChildren && toggle(n.NodeId))}
            onDoubleClick={() => n.IsVariable && onActivate?.(n)}
          >
            <button
              type="button"
              className={`tree-toggle${n.HasChildren ? '' : ' hidden'}${open ? ' open' : ''}`}
              onClick={(e) => {
                e.stopPropagation();
                toggle(n.NodeId);
              }}
              aria-label={open ? 'Свернуть' : 'Развернуть'}
            >
              <IconChevron size={14} />
            </button>
            {n.IsVariable ? <IconActivity size={14} /> : <IconFolder size={14} />}
            <span className="tree-label">{n.DisplayName || n.BrowseName}</span>
            {n.IsVariable && current === n.NodeId && <span className="linked-badge">текущий</span>}
            {owner && current !== n.NodeId && (
              <span className="used-badge" title={`Адрес сигнала ${owner}`}>
                занят: {owner}
              </span>
            )}
            {n.DataType && <span className="tree-count">{n.DataType}</span>}
            {n.IsVariable && (
              <button
                type="button"
                className="icon-btn read-btn"
                title="Считать значение"
                disabled={readings.get(n.NodeId)?.state === 'busy'}
                onClick={(e) => {
                  e.stopPropagation();
                  void read(n.NodeId);
                }}
                onDoubleClick={(e) => e.stopPropagation()}
              >
                <IconPlay size={14} />
              </button>
            )}
          </div>
          {n.IsVariable && <ReadingLine reading={readings.get(n.NodeId)} depth={depth} />}
          {n.HasChildren && open && render(n.NodeId, nodePath, depth + 1)}
        </div>
      );
    });
  }

  // Корень не ответил — дерево не показываем
  const root = children.get(ROOT);
  if (root?.state === 'error')
    return (
      <div className="card node-browser server-down">
        <IconAlert size={16} />
        <div>
          <div className="empty-title">Сервер недоступен</div>
          <div className="muted">{root.message}</div>
        </div>
        <button type="button" className="btn" onClick={() => void load(ROOT)}>
          Повторить
        </button>
      </div>
    );

  return <div className="card tree node-browser">{render(ROOT, [], 0)}</div>;
}

/** Результат чтения под переменной. */
function ReadingLine({ reading, depth }: { reading: Reading | undefined; depth: number }) {
  if (!reading) return null;
  const pad = { paddingLeft: 8 + (depth + 1) * 16 + 6 };
  if (reading.state === 'busy')
    return (
      <div className="reading muted" style={pad}>
        Чтение…
      </div>
    );
  return (
    <div className={`reading ${reading.ok ? 'ok' : 'fail'}`} style={pad}>
      {reading.ok ? <IconCheck size={12} /> : <IconAlert size={12} />} {reading.text}
    </div>
  );
}

/** Мнемокод из пути узла: уровни через точку, прописные, недопустимые символы — подчёркивание. */
export function mnemoFromPath(path: string[]) {
  return path.map((x) => x.replace(/[^A-Za-z0-9_]/g, '_').toUpperCase()).join('.');
}
