import { useEffect, useMemo, useRef, useState, type ReactNode } from "react";
import { errorText } from "../api/client";
import { mnemoLevelApi } from "../api/mnemoLevel";
import { LEVEL_SEPARATOR, signalApi, type Signal } from "../api/signal";
import { matches, Skeleton } from "../ui/common";
import { IconChevron, IconFolder, IconSearch } from "../ui/icons";
import { useToast } from "../ui/toast";

interface TreeNode {
  /** Путь узла — префикс мнемокода. */
  path: string;
  segment: string;
  children: TreeNode[];
  /** Сигналы прямо в узле. */
  signals: Signal[];
}

/** Куда раскрыть дерево: при смене key раскрывается путь до узла и прокручивается к сигналу или узлу. */
export interface PickerReveal {
  key: string;
  /** Мнемокод сигнала; null — только узел. */
  code: string | null;
  /** Путь узла; null — узел сигнала. */
  node: string | null;
}

interface SignalPickerProps {
  /** Мнемокод сигнала, выбранного кликом: подсветка и путь к нему. */
  chosen?: string | null;
  /** Отмеченные сигналы по мнемокоду: значок и подсветка пути. */
  marked?: ReadonlySet<string>;
  /** Подпись значка отмеченного сигнала. */
  markLabel?: string;
  /** Путь узла, выделенного цветом: подразделение измерения. */
  focus?: string | null;
  reveal?: PickerReveal | null;
  onSelect: (signal: Signal) => void;
  /** Двойной клик. */
  onPick?: (signal: Signal) => void;
  /** Подсказка под деревом. */
  hint: ReactNode;
  /** Заголовок над поиском; пусто — нет. */
  title?: ReactNode;
}

const SEARCH_LIMIT = 200;

const NO_MARKS: ReadonlySet<string> = new Set();

/** Дерево сигналов по уровням мнемокода с поиском: выбор сигнала для измерения или панели набора. */
export function SignalPicker({
  chosen = null,
  marked = NO_MARKS,
  markLabel = "",
  focus = null,
  reveal = null,
  onSelect,
  onPick,
  hint,
  title,
}: SignalPickerProps) {
  const toast = useToast();
  const [signals, setSignals] = useState<Signal[] | null>(null);
  const [names, setNames] = useState<Map<string, string>>(() => new Map());
  const [expanded, setExpanded] = useState<Set<string>>(() => new Set());
  const [query, setQuery] = useState("");
  const scroller = useRef<HTMLDivElement>(null);

  useEffect(() => {
    Promise.all([signalApi.list(), mnemoLevelApi.list()])
      .then(([list, levels]) => {
        setSignals(list);
        setNames(new Map(levels.map((l) => [l.MnemoCode, l.Name])));
      })
      .catch((e) => {
        setSignals([]);
        toast.error(errorText(e));
      });
  }, [toast]);

  const tree = useMemo(() => buildSignalTree(signals ?? []), [signals]);

  const chosenPath = useMemo(() => pathOf(chosen), [chosen]);
  const markedPath = useMemo(
    () => new Set([...marked].flatMap((code) => [...pathOf(code)])),
    [marked],
  );
  const focusPath = useMemo(
    () => new Set(focus ? prefixes(focus) : []),
    [focus],
  );

  function nodeClass(path: string) {
    return [
      chosenPath.has(path) && " on-path",
      markedPath.has(path) && " linked-path",
      focusPath.has(path) && " focus",
    ]
      .filter(Boolean)
      .join("");
  }

  // Смена цели — раскрыть путь до сигнала (или узла) и прокрутить к нему
  useEffect(() => {
    if (!reveal || !signals) return;
    const node = reveal.node ?? (reveal.code ? nodeOfCode(reveal.code) : null);
    if (!node) return;
    setQuery("");
    setExpanded((set) => new Set([...set, ...prefixes(node)]));
    requestAnimationFrame(() => {
      const box = scroller.current;
      const el =
        (reveal.code &&
          box?.querySelector<HTMLElement>(
            `[data-code="${CSS.escape(reveal.code)}"]`,
          )) ||
        box?.querySelector<HTMLElement>(`[data-path="${CSS.escape(node)}"]`);
      el?.scrollIntoView({ block: reveal.code ? "center" : "start" });
    });
    // Только при смене цели: клик по сигналу дерево не перематывает
  }, [reveal?.key, signals]);

  const found = useMemo(() => {
    if (!query.trim() || !signals) return null;
    return signals
      .filter((s) => matches(query, s.MnemoCode, s.Name))
      .slice(0, SEARCH_LIMIT);
  }, [query, signals]);

  function toggle(path: string) {
    setExpanded((set) => {
      const next = new Set(set);
      if (!next.delete(path)) next.add(path);
      return next;
    });
  }

  function leaf(s: Signal, depth: number, full = false) {
    const isMarked = marked.has(s.MnemoCode);
    return (
      <div
        key={s.UId}
        className={`tree-node tree-leaf${chosen === s.MnemoCode ? " active" : ""}${isMarked ? " linked" : ""}`}
        data-code={s.MnemoCode}
        style={{ paddingLeft: 8 + depth * 16 }}
        onClick={() => onSelect(s)}
        onDoubleClick={() => onPick?.(s)}
        title={s.MnemoCode}
      >
        <span className="tree-toggle hidden" />
        <span className="tree-label">
          {s.Name && s.Name !== s.MnemoCode ? (
            s.Name
          ) : (
            <span className="tree-unnamed">{s.MnemoCode}</span>
          )}{" "}
          <span className="tree-code">
            {full
              ? s.MnemoCode
              : s.MnemoCode.slice(s.MnemoCode.lastIndexOf(LEVEL_SEPARATOR) + 1)}
          </span>
        </span>
        {isMarked && markLabel && (
          <span className="linked-badge">{markLabel}</span>
        )}
      </div>
    );
  }

  function render(nodes: TreeNode[], depth: number): ReactNode {
    return nodes.map((n) => {
      const open = expanded.has(n.path);
      const name = names.get(n.path);
      return (
        <div key={n.path}>
          <div
            className={`tree-node${nodeClass(n.path)}`}
            style={{ paddingLeft: 8 + depth * 16 }}
            data-path={n.path}
            onClick={() => toggle(n.path)}
          >
            <span className={`tree-toggle${open ? " open" : ""}`}>
              <IconChevron size={14} />
            </span>
            <IconFolder size={14} />
            <span className="tree-label" title={n.path}>
              {name && name !== n.segment ? (
                <>
                  {name} <span className="tree-code">{n.segment}</span>
                </>
              ) : (
                <span className="tree-unnamed">{n.segment}</span>
              )}
            </span>
          </div>
          {open && (
            <>
              {render(n.children, depth + 1)}
              {n.signals.map((s) => leaf(s, depth + 1))}
            </>
          )}
        </div>
      );
    });
  }

  return (
    <div className="card picker">
      {title && <div className="picker-title">{title}</div>}
      <div className="card-toolbar">
        <div className="search">
          <IconSearch />
          <input
            className="input"
            placeholder="Поиск сигнала"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
          />
        </div>
      </div>
      <div className="tree picker-tree" ref={scroller}>
        {signals === null ? (
          <Skeleton />
        ) : found ? (
          found.length === 0 ? (
            <div className="empty">
              <div className="empty-title">Ничего не найдено</div>
            </div>
          ) : (
            found.map((s) => leaf(s, 0, true))
          )
        ) : (
          render(tree, 0)
        )}
      </div>
      <div className="picker-hint">{hint}</div>
    </div>
  );
}

/** Дерево сигналов: узлы — уровни мнемокода, листья — сигналы. */
function buildSignalTree(signals: Signal[]): TreeNode[] {
  const root: TreeNode = { path: "", segment: "", children: [], signals: [] };
  const index = new Map<string, TreeNode>();
  for (const s of signals) {
    const levels = s.MnemoCode.split(LEVEL_SEPARATOR).slice(0, -1);
    let node = root;
    let path = "";
    for (const level of levels) {
      path = path ? path + LEVEL_SEPARATOR + level : level;
      let child = index.get(path);
      if (!child) {
        child = { path, segment: level, children: [], signals: [] };
        index.set(path, child);
        node.children.push(child);
      }
      node = child;
    }
    node.signals.push(s);
  }
  const sort = (nodes: TreeNode[]) => {
    nodes.sort((a, b) => a.segment.localeCompare(b.segment));
    nodes.forEach((n) => {
      n.signals.sort((a, b) => a.MnemoCode.localeCompare(b.MnemoCode));
      sort(n.children);
    });
  };
  sort(root.children);
  return root.children;
}

/** Узел сигнала — мнемокод без последнего уровня. */
function nodeOfCode(code: string) {
  const cut = code.lastIndexOf(LEVEL_SEPARATOR);
  return cut > 0 ? code.slice(0, cut) : null;
}

/** Уровни на пути к сигналу: WBF.ZONE01.TEMP_ACT_C → WBF, WBF.ZONE01. */
function pathOf(code: string | null) {
  const node = code ? nodeOfCode(code) : null;
  return new Set(node ? prefixes(node) : []);
}

/** Все префиксы пути: WBF.ZONE01 → WBF, WBF.ZONE01. */
function prefixes(path: string) {
  const parts = path.split(LEVEL_SEPARATOR);
  return parts.map((_, i) => parts.slice(0, i + 1).join(LEVEL_SEPARATOR));
}
