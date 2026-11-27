import {
  useCallback,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from "react";
import { errorText } from "../api/client";
import {
  grafanaApi,
  measurementsDashboardUrl,
  type GrafanaSettings,
  type MeasurementFilter,
} from "../api/grafana";
import {
  isNoMethod,
  measurementApi,
  methodLabel,
  type Measurement,
} from "../api/measurement";
import { LEVEL_SEPARATOR, type Signal } from "../api/signal";
import { matches, pluralRecords, Skeleton } from "../ui/common";
import {
  IconActivity,
  IconCheck,
  IconChevron,
  IconFolder,
  IconSearch,
  IconSigma,
  IconX,
} from "../ui/icons";
import { GrafanaLink } from "../ui/grafana";
import { PageHeader } from "../ui/Layout";
import { SignalPicker } from "./SignalPicker";
import { useToast } from "../ui/toast";

/** Ось группировки измерений. */
type Mode = "unit" | "operation" | "parameter";

const MODES: { mode: Mode; label: string }[] = [
  { mode: "unit", label: "Подразделение" },
  { mode: "operation", label: "Операция" },
  { mode: "parameter", label: "Параметр" },
];

/** Выбранная группа: мнемокод по оси; null — все измерения. */
interface Selection {
  mode: Mode;
  key: string | null;
}

function codes(x: Measurement) {
  return `${x.UnitCode} / ${x.OperationCode} / ${x.ParameterCode}`;
}

/** Попадает ли измерение в группу: подразделение — вместе с вложенными. */
function inGroup(x: Measurement, { mode, key }: Selection) {
  if (key === null) return true;
  if (mode === "unit")
    return x.UnitCode === key || x.UnitCode.startsWith(key + LEVEL_SEPARATOR);
  return (mode === "operation" ? x.OperationCode : x.ParameterCode) === key;
}

/** Измерению нужен сигнал и он задан. */
function isLinked(x: Measurement) {
  return !isNoMethod(x.CalculationMethod) && !!x.SignalMnemoCode;
}

function parameterLabel(x: Measurement) {
  const name = x.ParameterName || x.ParameterCode;
  return x.UnitMeasure ? `${name}, ${x.UnitMeasure}` : name;
}

export function MeasurementPage() {
  const toast = useToast();
  const [items, setItems] = useState<Measurement[] | null>(null);
  const [selection, setSelection] = useState<Selection>({
    mode: "unit",
    key: null,
  });
  const [query, setQuery] = useState("");

  // Режим связывания: справа дерево сигналов, слева выбирается измерение
  const [linking, setLinking] = useState(false);
  const [current, setCurrent] = useState<string | null>(null);
  const [signal, setSignal] = useState<Signal | null>(null);
  const [busy, setBusy] = useState(false);

  // Без адреса Grafana в настройках модуля ссылок нет
  const [grafana, setGrafana] = useState<GrafanaSettings | null>(null);
  useEffect(() => {
    grafanaApi
      .settings()
      .then((s) => setGrafana(s.Url ? s : null))
      .catch(() => setGrafana(null));
  }, []);

  const load = useCallback(async () => {
    try {
      const list = await measurementApi.list();
      setItems([...list].sort((a, b) => codes(a).localeCompare(codes(b))));
    } catch (e) {
      setItems([]);
      toast.error(errorText(e));
    }
  }, [toast]);

  useEffect(() => {
    void load();
  }, [load]);

  const filtered = useMemo(
    () =>
      items?.filter(
        (x) =>
          inGroup(x, selection) &&
          matches(
            query,
            x.UnitCode,
            x.UnitName,
            x.OperationCode,
            x.OperationName,
            x.ParameterCode,
            x.ParameterName,
            x.SignalMnemoCode,
          ),
      ) ?? null,
    [items, selection, query],
  );

  const selected = items?.find((x) => x.UId === current) ?? null;
  // Сигнал выбранного измерения — значок «привязан» в дереве
  const linkedCodes = useMemo(
    () => new Set(selected?.SignalMnemoCode ? [selected.SignalMnemoCode] : []),
    [selected?.SignalMnemoCode],
  );

  function select(x: Measurement) {
    if (!linking || isNoMethod(x.CalculationMethod)) return;
    setCurrent(x.UId);
    setSignal(null);
  }

  function startLinking() {
    setLinking(true);
    // Сразу к первому непривязанному в текущем отборе
    const first = filtered?.find(
      (x) => !isNoMethod(x.CalculationMethod) && !x.SignalMnemoCode,
    );
    setCurrent(first?.UId ?? null);
    setSignal(null);
  }

  function stopLinking() {
    setLinking(false);
    setCurrent(null);
    setSignal(null);
  }

  async function save(target: Measurement, mnemoCode: string, done: string) {
    setBusy(true);
    try {
      const result = await measurementApi.save({
        ...target,
        SignalMnemoCode: mnemoCode,
      });
      if (!result.IsSuccess) {
        toast.error(
          result.ValidationErrors?.SignalMnemoCode ??
            result.Message ??
            "Не удалось сохранить",
        );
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

  async function link(
    target: Measurement | null = selected,
    picked: Signal | null = signal,
  ) {
    if (!target || !picked) return;
    if (
      !(await save(
        target,
        picked.MnemoCode,
        `${parameterLabel(target)} → ${picked.MnemoCode}`,
      ))
    )
      return;

    // Дальше — следующее непривязанное в таблице после текущего
    const list = filtered ?? [];
    const from = list.findIndex((x) => x.UId === target.UId);
    const next = [...list.slice(from + 1), ...list.slice(0, from)].find(
      (x) =>
        !isNoMethod(x.CalculationMethod) &&
        !x.SignalMnemoCode &&
        x.UId !== target.UId,
    );
    setCurrent(next?.UId ?? target.UId);
    setSignal(null);
  }

  async function unlink() {
    if (!selected?.SignalMnemoCode) return;
    await save(selected, "", `${parameterLabel(selected)}: сигнал снят`);
  }

  return (
    <>
      <PageHeader
        section="Справочники"
        title="Измерения"
        subtitle="Методы расчёта DCA: приходят по шине. Каждому задаётся сигнал — ряд, который смотрят в разрезе модели DCA."
        actions={
          linking ? (
            <div className="header-actions">
              <button
                className="btn btn-primary"
                disabled={!selected || !signal || busy}
                onClick={() => void link()}
              >
                <IconCheck /> Связать
              </button>
              <button
                className="btn"
                disabled={!selected?.SignalMnemoCode || busy}
                onClick={() => void unlink()}
              >
                <IconX /> Отвязать
              </button>
              <button className="btn" onClick={stopLinking}>
                Готово
              </button>
            </div>
          ) : (
            <button
              className="btn btn-primary"
              disabled={!items?.length}
              onClick={startLinking}
            >
              <IconActivity /> Связать с сигналом
            </button>
          )
        }
      />

      <div className={linking ? "split split-link" : "split"}>
        {!linking && (
          <GroupTree
            items={items ?? []}
            selection={selection}
            onSelect={setSelection}
            grafana={grafana}
          />
        )}

        <div className="card scroll-list">
          <div className="card-toolbar">
            <div className="search">
              <IconSearch />
              <input
                className="input"
                placeholder="Поиск"
                value={query}
                onChange={(e) => setQuery(e.target.value)}
              />
            </div>
            <span className="count">
              {linking && selection.key !== null && (
                <>
                  группа <span className="mono">{selection.key}</span> ·{" "}
                </>
              )}
              {filtered && pluralRecords(filtered.length)}
            </span>
          </div>

          {items === null ? (
            <Skeleton />
          ) : items.length === 0 ? (
            <div className="empty">
              <div className="empty-icon">
                <IconSigma size={22} />
              </div>
              <div className="empty-title">Записей пока нет</div>
              <div>
                Заведите метод расчёта в DCA — измерение придёт по шине.
              </div>
            </div>
          ) : filtered!.length === 0 ? (
            <div className="empty">
              <div className="empty-title">Ничего не найдено</div>
              <div>Попробуйте другой запрос.</div>
            </div>
          ) : (
            <div className="table-scroll">
              <table className="table">
                <thead>
                  <tr>
                    {linking ? (
                      <th>Подразделение / параметр</th>
                    ) : (
                      <>
                        <th>Подразделение</th>
                        <th>Операция</th>
                        <th>Параметр</th>
                      </>
                    )}
                    <th>Метод</th>
                    <th>Сигнал</th>
                  </tr>
                </thead>
                <tbody>
                  {filtered!.map((x) => {
                    const none = isNoMethod(x.CalculationMethod);
                    const cls = [
                      linking && !none && "selectable",
                      x.UId === current && "selected",
                      linking && none && "disabled",
                    ]
                      .filter(Boolean)
                      .join(" ");
                    return (
                      <tr
                        key={x.UId}
                        className={cls || undefined}
                        onClick={() => select(x)}
                      >
                        {linking ? (
                          <td>
                            <div>{parameterLabel(x)}</div>
                            <div className="mono muted">
                              {x.UnitCode} ·{" "}
                              {x.OperationName || x.OperationCode}
                            </div>
                          </td>
                        ) : (
                          <>
                            <td>
                              <Named code={x.UnitCode} name={x.UnitName} />
                            </td>
                            <td>
                              <Named
                                code={x.OperationCode}
                                name={x.OperationName}
                              />
                            </td>
                            <td>
                              <Named
                                code={x.ParameterCode}
                                name={parameterLabel(x)}
                              />
                            </td>
                          </>
                        )}
                        <td>{methodLabel(x.CalculationMethod)}</td>
                        <td>
                          {none ? (
                            <span className="muted">не нужен</span>
                          ) : x.SignalMnemoCode ? (
                            <Named
                              code={x.SignalMnemoCode}
                              name={x.SignalName}
                            />
                          ) : (
                            <span className="muted">не задан</span>
                          )}
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          )}
        </div>

        {linking && (
          <SignalPicker
            chosen={signal?.MnemoCode ?? null}
            marked={linkedCodes}
            markLabel="привязан"
            focus={selected?.UnitCode ?? null}
            reveal={
              selected && {
                key: selected.UId,
                code: selected.SignalMnemoCode,
                node: selected.SignalMnemoCode ? null : selected.UnitCode,
              }
            }
            onSelect={setSignal}
            onPick={(s) => {
              setSignal(s);
              void link(selected, s);
            }}
            hint="Двойной клик по сигналу — связать сразу"
          />
        )}
      </div>
    </>
  );
}

interface GroupNode {
  /** Мнемокод группы: путь подразделения, код операции или параметра. */
  key: string;
  label: string;
  name: string | null;
  /** Измерений в группе и вложенных. */
  total: number;
  /** Из них со своим сигналом. */
  linked: number;
  children: GroupNode[];
}

/** Подразделения — дерево по уровням мнемокода; операции и параметры — плоский список. */
function buildGroups(items: Measurement[], mode: Mode): GroupNode[] {
  const root: GroupNode = {
    key: "",
    label: "",
    name: null,
    total: 0,
    linked: 0,
    children: [],
  };
  const index = new Map<string, GroupNode>();

  for (const item of items) {
    const code =
      mode === "unit"
        ? item.UnitCode
        : mode === "operation"
          ? item.OperationCode
          : item.ParameterCode;
    const name =
      mode === "unit"
        ? item.UnitName
        : mode === "operation"
          ? item.OperationName
          : item.ParameterName;
    const levels = mode === "unit" ? code.split(LEVEL_SEPARATOR) : [code];

    let parent = root;
    let path = "";
    for (const level of levels) {
      path = path ? path + LEVEL_SEPARATOR + level : level;
      let node = index.get(path);
      if (!node) {
        node = {
          key: path,
          label: level,
          name: null,
          total: 0,
          linked: 0,
          children: [],
        };
        index.set(path, node);
        parent.children.push(node);
      }
      node.total++;
      if (isLinked(item)) node.linked++;
      parent = node;
    }
    parent.name = name;
  }

  const sort = (nodes: GroupNode[]) => {
    nodes.sort((a, b) => a.key.localeCompare(b.key));
    nodes.forEach((n) => sort(n.children));
  };
  sort(root.children);
  return root.children;
}

interface GroupTreeProps {
  items: Measurement[];
  selection: Selection;
  onSelect: (selection: Selection) => void;
  grafana: GrafanaSettings | null;
}

function GroupTree({ items, selection, onSelect, grafana }: GroupTreeProps) {
  const { mode } = selection;
  const groups = useMemo(() => buildGroups(items, mode), [items, mode]);
  const [expanded, setExpanded] = useState<Set<string>>(() => new Set());
  const linked = items.filter(isLinked).length;

  function toggle(key: string) {
    setExpanded((set) => {
      const next = new Set(set);
      if (!next.delete(key)) next.add(key);
      return next;
    });
  }

  function link(key: string | null) {
    if (!grafana) return null;
    const filter: MeasurementFilter = key === null ? {} : { [mode]: key };
    return (
      <GrafanaLink
        url={measurementsDashboardUrl(grafana, filter)}
        title={key === null ? "Все измерения" : `Измерения: ${key}`}
      />
    );
  }

  function render(nodes: GroupNode[], depth: number): ReactNode {
    return nodes.map((n) => {
      const open = expanded.has(n.key);
      return (
        <div key={n.key}>
          <div
            className={`tree-node${selection.key === n.key ? " active" : ""}`}
            style={{ paddingLeft: 8 + depth * 16 }}
            onClick={() => onSelect({ mode, key: n.key })}
          >
            <button
              type="button"
              className={`tree-toggle${n.children.length === 0 ? " hidden" : ""}${open ? " open" : ""}`}
              onClick={(e) => {
                e.stopPropagation();
                toggle(n.key);
              }}
              aria-label={open ? "Свернуть" : "Развернуть"}
            >
              <IconChevron size={14} />
            </button>
            <IconFolder size={14} />
            <span className="tree-label" title={n.key}>
              {n.name ? (
                <>
                  {n.name} <span className="tree-code">{n.label}</span>
                </>
              ) : (
                <span className="tree-unnamed">{n.label}</span>
              )}
            </span>
            <span className="tree-count" title="С сигналом / всего">
              {n.linked}/{n.total}
            </span>
            {n.linked > 0 && link(n.key)}
          </div>
          {open && render(n.children, depth + 1)}
        </div>
      );
    });
  }

  return (
    <div className="card tree">
      <div className="group-switch">
        {MODES.map((m) => (
          <button
            key={m.mode}
            type="button"
            className={m.mode === mode ? "active" : undefined}
            onClick={() => onSelect({ mode: m.mode, key: null })}
          >
            {m.label}
          </button>
        ))}
      </div>
      <div
        className={`tree-node${selection.key === null ? " active" : ""}`}
        style={{ paddingLeft: 8 }}
        onClick={() => onSelect({ mode, key: null })}
      >
        <span className="tree-toggle hidden" />
        <IconSigma size={14} />
        <span className="tree-label">Все измерения</span>
        <span className="tree-count" title="С сигналом / всего">
          {linked}/{items.length}
        </span>
        {linked > 0 && link(null)}
      </div>
      {render(groups, 0)}
    </div>
  );
}

function Named({ code, name }: { code: string; name: string | null }) {
  return (
    <>
      <div>{name || code}</div>
      {name && name !== code && <div className="mono muted">{code}</div>}
    </>
  );
}
