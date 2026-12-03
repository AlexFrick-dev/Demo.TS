import {
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
  type DragEvent,
  type PointerEvent,
  type ReactNode,
} from "react";
import { EMPTY_UID, errorText } from "../api/client";
import { grafanaApi, type GrafanaSettings } from "../api/grafana";
import { signalApi, type Signal } from "../api/signal";
import {
  GRID_WIDTH,
  newPanel,
  PANEL_HEIGHTS,
  PANEL_WIDTHS,
  WINDOW_ROWS,
  PanelKind,
  panelKindLabels,
  signalSetApi,
  type SignalSet,
  type SignalSetPanel,
} from "../api/signalSet";
import { Skeleton } from "../ui/common";
import { useConfirm } from "../ui/confirm";
import { GrafanaLink } from "../ui/grafana";
import { IconLayers, IconPencil, IconPlus, IconTrash, IconX } from "../ui/icons";
import { PageHeader } from "../ui/Layout";
import { Field, Modal } from "../ui/Modal";
import { useToast } from "../ui/toast";
import { SignalPicker } from "./SignalPicker";
import { SignalStatesModal } from "./SignalStatesModal";

/** Тип данных перетаскивания: ключ ряда сигнала. */
const DRAG_TYPE = "application/x-ts-signal";
const PANEL_DRAG_TYPE = "application/x-ts-panel";

function emptySet(): SignalSet {
  return {
    UId: EMPTY_UID,
    Name: "",
    Description: null,
    DashboardUid: null,
    SignalCodes: [],
    Panels: [{ ...newPanel(), X: 0, Y: 0 }],
  };
}

function overlaps(a: SignalSetPanel, b: SignalSetPanel): boolean {
  return (a.X ?? 0) < (b.X ?? 0) + b.Width && (b.X ?? 0) < (a.X ?? 0) + a.Width &&
    (a.Y ?? 0) < (b.Y ?? 0) + b.Height && (b.Y ?? 0) < (a.Y ?? 0) + a.Height;
}

function fits(panels: SignalSetPanel[], index: number, x: number, y: number, width = panels[index].Width, height = panels[index].Height): boolean {
  if (x < 0 || y < 0 || x + width > GRID_WIDTH) return false;
  const candidate = { ...panels[index], X: x, Y: y, Width: width, Height: height };
  return panels.every((panel, i) => i === index || !overlaps(candidate, panel));
}

function nextFreePosition(panels: SignalSetPanel[], width: number, height: number) {
  const bottom = Math.max(0, ...panels.map((panel) => (panel.Y ?? 0) + panel.Height));
  for (let y = 0; y <= bottom; y++)
    for (let x = 0; x <= GRID_WIDTH - width; x++)
      if (panels.every((panel) => !overlaps({ ...panel, X: x, Y: y, Width: width, Height: height }, panel)))
        return { X: x, Y: y };
  return { X: 0, Y: bottom };
}

function dashboardUrl(grafana: GrafanaSettings, set: SignalSet) {
  return `${grafana.Url}/d/${set.DashboardUid}`;
}

/** Убирает сигнал со всех панелей. */
function unplace(set: SignalSet, code: number): SignalSet {
  return {
    ...set,
    Panels: set.Panels.map((p) =>
      p.SignalCodes.includes(code)
        ? { ...p, SignalCodes: p.SignalCodes.filter((c) => c !== code) }
        : p,
    ),
  };
}

/**
 * Кладёт сигнал на панель: перед сигналом before или в конец; panel null — снять с панели.
 * Сигнал лежит не больше чем на одной панели, поэтому с прежней он снимается.
 */
function place(
  set: SignalSet,
  code: number,
  panel: number | null,
  before: number | null = null,
): SignalSet {
  const next = unplace(set, code);
  if (panel === null) return next;
  return {
    ...next,
    Panels: next.Panels.map((p, i) => {
      if (i !== panel) return p;
      const codes = [...p.SignalCodes];
      const at = before === null ? -1 : codes.indexOf(before);
      codes.splice(at < 0 ? codes.length : at, 0, code);
      return { ...p, SignalCodes: codes };
    }),
  };
}

function dragCode(e: DragEvent): number | null {
  const raw = e.dataTransfer.getData(DRAG_TYPE);
  return raw ? Number(raw) : null;
}

function startDrag(e: DragEvent, code: number) {
  e.stopPropagation();
  e.dataTransfer.setData(DRAG_TYPE, String(code));
  e.dataTransfer.effectAllowed = "move";
}

/** Обработчики зоны сброса; over — подсветка, пока над зоной тащат сигнал. */
function useDropZone(onDrop: (code: number) => void) {
  const [over, setOver] = useState(false);
  return {
    over,
    props: {
      onDragOver: (e: DragEvent) => {
        if (!e.dataTransfer.types.includes(DRAG_TYPE)) return;
        e.preventDefault();
        e.dataTransfer.dropEffect = "move";
        setOver(true);
      },
      onDragLeave: (e: DragEvent) => {
        if (!e.currentTarget.contains(e.relatedTarget as Node)) setOver(false);
      },
      onDrop: (e: DragEvent) => {
        e.preventDefault();
        setOver(false);
        const code = dragCode(e);
        if (code !== null) onDrop(code);
      },
    },
  };
}

export function SignalSetPage() {
  const toast = useToast();
  const confirm = useConfirm();

  const [sets, setSets] = useState<SignalSet[] | null>(null);
  const [signals, setSignals] = useState<Signal[]>([]);
  const [statesSignal, setStatesSignal] = useState<Signal | null>(null);
  // Без адреса Grafana в настройках модуля ссылок нет
  const [grafana, setGrafana] = useState<GrafanaSettings | null>(null);

  // Черновик открытого набора; изменения живут в нём до «Сохранить»
  const [draft, setDraft] = useState<SignalSet | null>(null);
  const [dirty, setDirty] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [active, setActive] = useState<number | null>(null);
  // Справа открыто дерево сигналов: щелчок добавляет сигнал в набор или убирает
  const [picking, setPicking] = useState(false);
  const [metadataSet, setMetadataSet] = useState<SignalSet | null>(null);
  const [metadataError, setMetadataError] = useState<string | null>(null);

  const load = useCallback(async () => {
    try {
      setSets(await signalSetApi.list());
    } catch (e) {
      setSets([]);
      toast.error(errorText(e));
    }
  }, [toast]);

  useEffect(() => {
    void load();
    signalApi
      .list()
      .then(setSignals)
      .catch((e) => toast.error(errorText(e)));
    grafanaApi
      .settings()
      .then((s) => setGrafana(s.Url ? s : null))
      .catch(() => setGrafana(null));
  }, [load, toast]);

  const byCode = useMemo(
    () => new Map(signals.map((s) => [s.Code ?? 0, s])),
    [signals],
  );

  async function open(next: SignalSet | null): Promise<boolean> {
    if (
      dirty &&
      !(await confirm({
        title: "Отменить изменения?",
        text: "Набор не сохранён.",
        confirmText: "Отменить",
        danger: true,
      }))
    )
      return false;
    setDraft(next && structuredClone(next));
    setDirty(false);
    setError(null);
    setActive(null);
    setPicking(false);
    return true;
  }

  function change(update: (set: SignalSet) => SignalSet) {
    setDraft((d) => d && update(d));
    setDirty(true);
  }

  function openMetadata(set: SignalSet) {
    setMetadataSet(structuredClone(set));
    setMetadataError(null);
  }

  async function saveMetadata() {
    if (!metadataSet) return;
    const name = metadataSet.Name.trim();
    if (!name) {
      setMetadataError("Укажи название набора.");
      return;
    }
    if (metadataSet.UId === EMPTY_UID) {
      const next = { ...metadataSet, Name: name, Description: metadataSet.Description?.trim() || null };
      setMetadataSet(null);
      // Новый набор — черновик до «Сохранить»; несохранённый текущий набор требует подтверждения
      if (await open(next)) setDirty(true);
      return;
    }
    setBusy(true);
    try {
      const current = sets?.find((item) => item.UId === metadataSet.UId);
      if (!current) return;
      const result = await signalSetApi.save({
        ...current,
        Name: name,
        Description: metadataSet.Description?.trim() || null,
      });
      if (!result.IsSuccess) {
        setMetadataError(Object.values(result.ValidationErrors ?? {}).join("; ") || result.Message || "Не сохранено");
        return;
      }
      const list = await signalSetApi.list();
      setSets(list);
      setDraft((openDraft) => openDraft?.UId === metadataSet.UId
        ? { ...openDraft, Name: name, Description: metadataSet.Description?.trim() || null }
        : openDraft);
      setMetadataSet(null);
      toast.success(`Название и описание набора «${name}» сохранены`);
    } catch (e) {
      setMetadataError(errorText(e));
    } finally {
      setBusy(false);
    }
  }

  function changePanel(index: number, update: Partial<SignalSetPanel>) {
    change((d) => {
      const panels = [...d.Panels];
      const panel = { ...panels[index], ...update };
      panel.X = Math.min(panel.X ?? 0, GRID_WIDTH - panel.Width);
      panels[index] = panel;
      if (update.Width !== undefined || update.Height !== undefined) {
        const placed = [panel];
        const others = panels.map((_, i) => i).filter(i => i !== index)
          .sort((a, b) => (panels[a].Y ?? 0) - (panels[b].Y ?? 0));
        for (const i of others) {
          let next = panels[i];
          for (;;) {
            const conflicts = placed.filter(p => overlaps(p, next));
            if (!conflicts.length) break;
            next = { ...next, Y: Math.max(...conflicts.map(p => (p.Y ?? 0) + p.Height)) };
          }
          placed.push(next);
          panels[i] = next;
        }
      }
      return { ...d, Panels: panels };
    });
  }

  function movePanel(index: number, x: number, y: number) {
    if (!draft || !fits(draft.Panels, index, x, y)) return;
    changePanel(index, { X: x, Y: y });
    setActive(index);
  }

  // Сигналы удалённой панели остаются в наборе — вернутся в список неразложенных
  function removePanel(index: number) {
    change((d) => ({ ...d, Panels: d.Panels.filter((_, i) => i !== index) }));
    setActive(null);
  }

  function addPanel() {
    change((d) => {
      const panel = newPanel();
      Object.assign(panel, nextFreePosition(d.Panels, panel.Width, panel.Height));
      return { ...d, Panels: [...d.Panels, panel] };
    });
    setActive(draft?.Panels.length ?? 0);
  }

  /** Щелчок в дереве: сигнала нет в наборе — добавить, есть — убрать из набора и с панели. */
  function toggleInSet(signal: Signal) {
    if (signal.Code === null) return;
    const code = signal.Code;
    change((d) =>
      d.SignalCodes.includes(code)
        ? {
            ...unplace(d, code),
            SignalCodes: d.SignalCodes.filter((c) => c !== code),
          }
        : { ...d, SignalCodes: [...d.SignalCodes, code] },
    );
  }

  function removeFromSet(code: number) {
    change((d) => ({
      ...unplace(d, code),
      SignalCodes: d.SignalCodes.filter((c) => c !== code),
    }));
  }

  function moveSignal(
    code: number,
    panel: number | null,
    before: number | null = null,
  ) {
    change((d) => place(d, code, panel, before));
    if (panel !== null) setActive(panel);
  }

  // Номер панели сигнала, с единицы; нет — не разложен
  const panelOf = useMemo(() => {
    const map = new Map<number, number>();
    draft?.Panels.forEach((p, i) =>
      p.SignalCodes.forEach((c) => map.set(c, i + 1)),
    );
    return map;
  }, [draft]);

  const inSet = useMemo(
    () =>
      new Set(
        (draft?.SignalCodes ?? [])
          .map((c) => byCode.get(c)?.MnemoCode)
          .filter((m): m is string => !!m),
      ),
    [draft?.SignalCodes, byCode],
  );

  async function save() {
    if (!draft) return;
    setBusy(true);
    try {
      const result = await signalSetApi.save(draft);
      if (!result.IsSuccess) {
        setError(
          Object.values(result.ValidationErrors ?? {}).join("; ") ||
            result.Message ||
            "Не сохранено",
        );
        return;
      }
      setError(null);
      const list = await signalSetApi.list();
      setSets(list);
      setDraft(
        structuredClone(list.find((x) => x.UId === result.UId) ?? draft),
      );
      setDirty(false);
      toast.success(
        `Набор «${draft.Name.trim()}» сохранён, дашборд Grafana обновлён`,
      );
    } catch (e) {
      toast.error(errorText(e));
    } finally {
      setBusy(false);
    }
  }

  async function remove() {
    if (!draft || draft.UId === EMPTY_UID) return;
    if (
      !(await confirm({
        title: `Удалить набор «${draft.Name}»?`,
        text: "Дашборд набора тоже удалится.",
        confirmText: "Удалить",
        danger: true,
      }))
    )
      return;
    try {
      await signalSetApi.remove(draft.UId);
      toast.success(`Набор «${draft.Name}» удалён`);
      setDraft(null);
      setDirty(false);
      await load();
    } catch (e) {
      toast.error(errorText(e));
    }
  }

  const saved = draft !== null && draft.UId !== EMPTY_UID;

  return (
    <>
      <PageHeader
        section="Наблюдение"
        title="Наборы сигналов"
        subtitle="Набор — свой список сигналов поверх иерархии. Сигналы набора раскладываются по панелям перетаскиванием; по набору модуль строит дашборд Grafana."
        actions={
          draft && (
            <div className="header-actions">
              {saved && grafana && !dirty && (
                <GrafanaLink
                  url={dashboardUrl(grafana, draft)}
                  layoutRows={Math.max(1, ...draft.Panels.map(panel => (panel.Y ?? 0) + panel.Height))}
                  title={`Набор «${draft.Name}»`}
                />
              )}
              {saved && (
                <button
                  className="btn"
                  onClick={() => void remove()}
                  disabled={busy}
                >
                  <IconTrash /> Удалить
                </button>
              )}
              <button
                className="btn btn-primary"
                onClick={() => void save()}
                disabled={busy || !dirty}
              >
                Сохранить
              </button>
            </div>
          )
        }
      />

      <div className={`split split-sets${picking && draft ? " picking" : ""}`}>
        <div className="set-side">
          <div className="card">
            <div className="card-toolbar">
              <span className="count">Наборы</span>
              <button className="btn" onClick={() => openMetadata(emptySet())}>
                <IconPlus /> Новый
              </button>
            </div>
            {sets === null ? (
              <Skeleton />
            ) : sets.length === 0 ? (
              <div className="empty">
                <div className="empty-title">Наборов пока нет</div>
                <div>Соберите сигналы, которые смотрят вместе.</div>
              </div>
            ) : (
              <div className="tree set-list">
                {sets.map((s) => (
                  <div
                    key={s.UId}
                    className={`tree-node${draft?.UId === s.UId ? " active" : ""}`}
                    onClick={() => void open(s)}
                  >
                    <IconLayers size={14} />
                    <span className="tree-label" title={s.Description ?? s.Name}>
                      {s.Name}
                    </span>
                    <span className="tree-count" title="Панелей / сигналов">
                      {s.Panels.length}/{s.SignalCodes.length}
                    </span>
                    {grafana && (
                      <GrafanaLink
                        url={dashboardUrl(grafana, s)}
                        layoutRows={Math.max(1, ...s.Panels.map(panel => (panel.Y ?? 0) + panel.Height))}
                        title={`Набор «${s.Name}»`}
                      />
                    )}
                    <button
                      className="icon-btn"
                      onClick={(e) => { e.stopPropagation(); openMetadata(s); }}
                      title={`Редактировать набор «${s.Name}»`}
                      aria-label={`Редактировать набор «${s.Name}»`}
                    >
                      <IconPencil />
                    </button>
                  </div>
                ))}
              </div>
            )}
          </div>

          {draft && (
            <SetSignals
              set={draft}
              byCode={byCode}
              panelOf={panelOf}
              picking={picking}
              onPick={() => setPicking((p) => !p)}
              onRemove={removeFromSet}
              onUnplace={(code) => moveSignal(code, null)}
            />
          )}
        </div>

        {draft === null ? (
          <div className="card">
            <div className="empty">
              <div className="empty-icon">
                <IconLayers size={22} />
              </div>
              <div className="empty-title">Выберите набор</div>
              <div>Или создайте новый.</div>
            </div>
          </div>
        ) : (
          <div className="set-editor">
            {error && <div className="notice notice-error">{error}</div>}
            <div className="card">
              <div className="card-toolbar">
                <span className="count">
                  Раскладка дашборда · перетащите панель в свободное место сетки, в том числе под соседнюю панель
                </span>
                <button className="btn" onClick={addPanel}>
                  <IconPlus /> Панель
                </button>
              </div>
              <LayoutPreview
                set={draft}
                byCode={byCode}
                active={active}
                onSelect={(index) => setActive((current) => current === index ? null : index)}
                onChange={changePanel}
                onMove={movePanel}
                onRemove={removePanel}
                onDrop={(code, panel) => moveSignal(code, panel)}
              />
            </div>
            {active !== null && draft.Panels[active] && (
              <div className="card set-panel-signals" onDragOver={(e) => e.preventDefault()}>
                <div className="card-toolbar">
                  <span className="count">Панель {active + 1}</span>
                  <button className="icon-btn" type="button" title="Свернуть" onClick={() => setActive(null)}>×</button>
                </div>
                <div className="set-panel-settings">
                  <Field label="Название"><input className="input" value={draft.Panels[active].Title ?? ""} placeholder={panelTitle({ ...draft.Panels[active], Title: null }, byCode)} onChange={(e) => changePanel(active, { Title: e.target.value })} /></Field>
                  <Field label="Тип"><select className="input select" value={draft.Panels[active].Kind} onChange={(e) => changePanel(active, { Kind: Number(e.target.value) as PanelKind })}>{Object.entries(panelKindLabels).map(([kind, label]) => <option key={kind} value={kind}>{label}</option>)}</select></Field>
                  <Field label="Ширина"><select className="input select" value={draft.Panels[active].Width} onChange={(e) => changePanel(active, { Width: Number(e.target.value) })}>{PANEL_WIDTHS.map((w) => <option key={w.value} value={w.value}>{w.label}</option>)}</select></Field>
                  <Field label="Высота">
                    <select className="input select" value={draft.Panels[active].Height} onChange={(e) => changePanel(active, { Height: Number(e.target.value) })}>
                      {!PANEL_HEIGHTS.some(h => h.value === draft.Panels[active].Height) && (
                        <option hidden value={draft.Panels[active].Height}>{draft.Panels[active].Height}/{WINDOW_ROWS}</option>
                      )}
                      {PANEL_HEIGHTS.map(h => <option key={h.value} value={h.value}>{h.label}</option>)}
                    </select>
                  </Field>
                </div>
                <div className="card-toolbar"><span className="count">Сигналы</span></div>
                <table className="table set-panel-signals-table">
                  <thead><tr><th>Название</th><th>Мнемокод</th>
                    {(draft.Panels[active].Kind === PanelKind.StateTimeline || draft.Panels[active].Kind === PanelKind.Stat) && <th className="shrink">Состояния</th>}
                    <th className="shrink">Действия</th></tr></thead>
                  <tbody>
                    {draft.Panels[active].SignalCodes.length === 0 && <tr><td
                      colSpan={draft.Panels[active].Kind === PanelKind.StateTimeline || draft.Panels[active].Kind === PanelKind.Stat ? 4 : 3}
                      className="set-signals-empty">Перетащите сюда сигналы из списка набора слева</td></tr>}
                    {draft.Panels[active].SignalCodes.map((code) => (
                      <PanelSignal key={code} code={code} byCode={byCode}
                        onEditStates={draft.Panels[active].Kind === PanelKind.StateTimeline || draft.Panels[active].Kind === PanelKind.Stat ? setStatesSignal : undefined}
                        onDropBefore={(dropped) => dropped !== code && moveSignal(dropped, active, code)}
                        onUnplace={() => moveSignal(code, null)} />
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        )}

        {picking && draft && (
          <SignalPicker
            title={
              <>
                <span>Сигналы набора «{draft.Name.trim() || "новый"}»</span>
                <button className="btn" onClick={() => setPicking(false)}>
                  Готово
                </button>
              </>
            }
            marked={inSet}
            markLabel="в наборе"
            onSelect={toggleInSet}
            hint="Щелчок по сигналу — добавить в набор или убрать из него"
          />
        )}
      </div>
      {metadataSet && (
        <Modal
          className="modal-wide"
          title={metadataSet.UId === EMPTY_UID ? "Новый набор сигналов" : "Редактирование набора"}
          subtitle="Укажи название и описание набора."
          onClose={() => setMetadataSet(null)}
          onSubmit={() => void saveMetadata()}
          submitText={metadataSet.UId === EMPTY_UID ? "Продолжить" : "Сохранить"}
          busy={busy}
        >
          <div className="set-metadata-fields">
            <Field label="Название" required>
              <input className="input" autoFocus value={metadataSet.Name} placeholder="Нагрев: зоны печи" onChange={(e) => setMetadataSet((d) => d && { ...d, Name: e.target.value })} />
            </Field>
            <Field label="Описание">
              <textarea className="input" rows={3} value={metadataSet.Description ?? ""} placeholder="Для кого и зачем набор" onChange={(e) => setMetadataSet((d) => d && { ...d, Description: e.target.value })} />
            </Field>
          </div>
          {metadataError && <div className="notice notice-error">{metadataError}</div>}
        </Modal>
      )}
      {statesSignal && (
        <SignalStatesModal
          signal={statesSignal}
          onClose={() => setStatesSignal(null)}
          onSaved={(states) => {
            setSignals((current) => current.map((signal) =>
              signal.UId === statesSignal.UId ? { ...signal, StateMappings: states } : signal,
            ));
            setStatesSignal(null);
            toast.success("Состояния сохранены");
          }}
        />
      )}
    </>
  );
}

function signalLabel(code: number, byCode: Map<number, Signal>) {
  const s = byCode.get(code);
  return {
    name: s?.Name || s?.MnemoCode || `сигнал ${code}`,
    mnemo: s?.MnemoCode ?? "удалён из справочника",
  };
}

/** Сигналы набора: неразложенные сверху; список — и зона сброса «снять с панели». */
function SetSignals({
  set,
  byCode,
  panelOf,
  picking,
  onPick,
  onRemove,
  onUnplace,
}: {
  set: SignalSet;
  byCode: Map<number, Signal>;
  panelOf: Map<number, number>;
  picking: boolean;
  onPick: () => void;
  onRemove: (code: number) => void;
  onUnplace: (code: number) => void;
}) {
  const drop = useDropZone(onUnplace);
  const ordered = useMemo(
    () =>
      [...set.SignalCodes].sort(
        (a, b) =>
          (panelOf.get(a) ?? 0) - (panelOf.get(b) ?? 0) ||
          signalLabel(a, byCode).mnemo.localeCompare(
            signalLabel(b, byCode).mnemo,
          ),
      ),
    [set.SignalCodes, panelOf, byCode],
  );
  const loose = set.SignalCodes.filter((c) => !panelOf.has(c)).length;

  return (
    <div
      className={`card set-pool${drop.over ? " drop-over" : ""}`}
      {...drop.props}
    >
      <div className="card-toolbar">
        <span className="count">
          Сигналы набора · {set.SignalCodes.length}
          {loose > 0 && ` · не разложено ${loose}`}
        </span>
        <button
          className={`btn${picking ? " btn-primary" : ""}`}
          onClick={onPick}
        >
          {picking ? (
            "Готово"
          ) : (
            <>
              <IconPlus /> Добавить
            </>
          )}
        </button>
      </div>
      {ordered.length === 0 ? (
        <div className="empty">
          <div>Добавьте сигналы из дерева, затем перетащите их на панели.</div>
        </div>
      ) : (
        <div className="set-pool-list">
          {ordered.map((code) => {
            const { name, mnemo } = signalLabel(code, byCode);
            const panel = panelOf.get(code);
            return (
              <div
                key={code}
                className={`set-pool-item${panel ? "" : " loose"}`}
                draggable
                onDragStart={(e) => startDrag(e, code)}
                title={`${mnemo} — перетащите на панель`}
              >
                <span className="set-pool-name">
                  {name}
                  <span className="mono">{mnemo}</span>
                </span>
                {panel ? (
                  <span
                    className="set-preview-num"
                    title={`На панели ${panel}`}
                  >
                    {panel}
                  </span>
                ) : (
                  <span className="set-pool-loose">не на панели</span>
                )}
                <button
                  type="button"
                  className="icon-btn"
                  title="Убрать из набора"
                  onClick={() => onRemove(code)}
                >
                  <IconX size={12} />
                </button>
              </div>
            );
          })}
        </div>
      )}
      <div className="picker-hint">
        Перетащите сигнал на панель; обратно сюда — снять с панели
      </div>
    </div>
  );
}

function panelTitle(panel: SignalSetPanel, byCode: Map<number, Signal>) {
  if (panel.Title?.trim()) return panel.Title.trim();
  if (panel.SignalCodes.length === 0) return "Нет сигналов";
  if (panel.SignalCodes.length > 3)
    return `${panel.SignalCodes.length} сигналов`;
  return panel.SignalCodes.map((c) => signalLabel(c, byCode).name).join(", ");
}

/** Та же координатная сетка 24 колонки, что и у Grafana. */
function LayoutPreview({
  set,
  byCode,
  active,
  onSelect,
  onChange,
  onMove,
  onRemove,
  onDrop,
}: {
  set: SignalSet;
  byCode: Map<number, Signal>;
  active: number | null;
  onSelect: (index: number) => void;
  onChange: (index: number, update: Partial<SignalSetPanel>) => void;
  onMove: (index: number, x: number, y: number) => void;
  onRemove: (index: number) => void;
  onDrop: (code: number, panel: number) => void;
}) {
  const [drag, setDrag] = useState<{ index: number; offsetX: number; offsetY: number } | null>(null);
  const source = drag?.index ?? null;
  const [target, setTarget] = useState<{ x: number; y: number } | null>(null);
  if (set.Panels.length === 0)
    return <div className="empty">Добавьте панель.</div>;
  const bottom = Math.max(WINDOW_ROWS, ...set.Panels.map(panel => (panel.Y ?? 0) + panel.Height)) + (source === null ? 0 : WINDOW_ROWS);
  function pointerInGrid(e: DragEvent<HTMLDivElement>) {
    const bounds = e.currentTarget.getBoundingClientRect();
    const styles = getComputedStyle(e.currentTarget);
    const left = bounds.left + parseFloat(styles.paddingLeft);
    const top = bounds.top + parseFloat(styles.paddingTop);
    const cell = (e.currentTarget.clientWidth - parseFloat(styles.paddingLeft) - parseFloat(styles.paddingRight) + 2) / GRID_WIDTH;
    return {
      x: (e.clientX - left) / cell,
      y: (e.clientY - top + e.currentTarget.scrollTop) / 14,
    };
  }
  function position(e: DragEvent<HTMLDivElement>, grip: NonNullable<typeof drag>) {
    const pointer = pointerInGrid(e);
    return {
      x: Math.max(0, Math.min(GRID_WIDTH - set.Panels[grip.index].Width, Math.round(pointer.x - grip.offsetX))),
      y: Math.max(0, Math.round(pointer.y - grip.offsetY)),
    };
  }
  return (
    <div
      className={`set-preview set-preview-coordinate${source !== null ? " panel-dragging" : ""}`}
      style={{ gridTemplateColumns: `repeat(${GRID_WIDTH}, minmax(0, 1fr))`, gridTemplateRows: `repeat(${bottom}, 12px)` }}
      onDragStart={(e) => {
        if (!e.dataTransfer.types.includes(PANEL_DRAG_TYPE)) return;
        const index = Number(e.dataTransfer.getData(PANEL_DRAG_TYPE));
        const panel = set.Panels[index];
        const pointer = pointerInGrid(e);
        const x = panel.X ?? 0;
        const y = panel.Y ?? 0;
        setDrag({ index, offsetX: pointer.x - x, offsetY: pointer.y - y });
        setTarget({ x, y });
      }}
      onDragEnd={() => { setDrag(null); setTarget(null); }}
      onDragOver={(e) => {
        if (!drag || !e.dataTransfer.types.includes(PANEL_DRAG_TYPE)) return;
        e.preventDefault();
        e.dataTransfer.dropEffect = "move";
        const next = position(e, drag);
        setTarget(fits(set.Panels, drag.index, next.x, next.y) ? next : null);
      }}
      onDrop={(e) => {
        if (!drag || !e.dataTransfer.types.includes(PANEL_DRAG_TYPE)) return;
        e.preventDefault();
        const next = position(e, drag);
        if (fits(set.Panels, drag.index, next.x, next.y)) onMove(drag.index, next.x, next.y);
        setDrag(null);
        setTarget(null);
      }}
    >
      {set.Panels.map((panel, i) => (
        <PreviewPanel
          key={i}
          index={i}
          panel={panel}
          byCode={byCode}
          active={active === i}
          onSelect={() => onSelect(i)}
          onChange={(update) => onChange(i, update)}
          onRemove={() => onRemove(i)}
          onDrop={(code) => onDrop(code, i)}
        />
      ))}
      {source !== null && target && (
        <div className="set-preview-target" style={{ gridColumn: `${target.x + 1} / span ${set.Panels[source].Width}`, gridRow: `${target.y + 1} / span ${set.Panels[source].Height}` }} />
      )}
    </div>
  );
}

function PreviewPanel({
  index,
  panel,
  byCode,
  active,
  onSelect,
  onChange,
  onRemove,
  onDrop,
}: {
  index: number;
  panel: SignalSetPanel;
  byCode: Map<number, Signal>;
  active: boolean;
  onSelect: () => void;
  onChange: (update: Partial<SignalSetPanel>) => void;
  onRemove: () => void;
  onDrop: (code: number) => void;
}) {
  const drop = useDropZone(onDrop);
  const resize = useRef<{ axis: "width" | "height"; start: number; value: number; step: number } | null>(null);
  function startResize(e: PointerEvent<HTMLButtonElement>, axis: "width" | "height") {
    e.stopPropagation();
    e.preventDefault();
    const preview = e.currentTarget.closest(".set-preview");
    if (!preview) return;
    const styles = getComputedStyle(preview);
    const gap = parseFloat(styles.columnGap) || 0;
    const cell = (preview.clientWidth - parseFloat(styles.paddingLeft) - parseFloat(styles.paddingRight) - gap * (GRID_WIDTH - 1)) / GRID_WIDTH + gap;
    resize.current = { axis, start: axis === "width" ? e.clientX : e.clientY, value: axis === "width" ? panel.Width : panel.Height, step: axis === "width" ? cell : 14 };
    e.currentTarget.setPointerCapture(e.pointerId);
  }
  function moveResize(e: PointerEvent<HTMLButtonElement>) {
    const state = resize.current;
    if (!state) return;
    const values = (state.axis === "width" ? PANEL_WIDTHS : PANEL_HEIGHTS).map((item) => item.value);
    const delta = (state.axis === "width" ? e.clientX : e.clientY) - state.start;
    const target = state.value + delta / state.step;
    const nearest = values.reduce((best, value) => Math.abs(value - target) < Math.abs(best - target) ? value : best);
    if (nearest !== (state.axis === "width" ? panel.Width : panel.Height)) onChange(state.axis === "width" ? { Width: nearest } : { Height: nearest });
  }
  return (
    <div
      className={`set-preview-panel${active ? " active" : ""}${drop.over ? " drop-over" : ""}`}
      style={{ gridColumn: `${(panel.X ?? 0) + 1} / span ${panel.Width}`, gridRow: `${(panel.Y ?? 0) + 1} / span ${panel.Height}` }}
      onClick={onSelect}
      {...drop.props}
      draggable
      onDragStart={(e) => {
        if ((e.target as HTMLElement).closest("button, input, select")) { e.preventDefault(); return; }
        e.dataTransfer.setData(PANEL_DRAG_TYPE, String(index));
        e.dataTransfer.effectAllowed = "move";
      }}
      onDragOver={(e) => { if (!e.dataTransfer.types.includes(PANEL_DRAG_TYPE)) drop.props.onDragOver(e); }}
      onDragLeave={drop.props.onDragLeave}
      onDrop={(e) => {
        if (!e.dataTransfer.types.includes(PANEL_DRAG_TYPE)) drop.props.onDrop(e);
      }}
    >
      <div className="set-preview-summary">
        <span className="set-preview-num">{index + 1}</span>
        <span className="set-preview-title">{panelTitle(panel, byCode)}</span>
        <span className="set-preview-kind">{panelKindLabels[panel.Kind]}</span>
      </div>
      <button type="button" className="icon-btn set-preview-remove" onClick={(e) => { e.stopPropagation(); onRemove(); }} title="Удалить панель: сигналы останутся в наборе" aria-label="Удалить панель"><IconX size={12} /></button>
      <button type="button" className="set-resize-handle set-resize-width" aria-label="Изменить ширину панели" title="Тяни для изменения ширины по шагам" onPointerDown={(e) => startResize(e, "width")} onPointerMove={moveResize} onPointerUp={() => { resize.current = null; }} onClick={(e) => e.stopPropagation()} />
      <button type="button" className="set-resize-handle set-resize-height" aria-label="Изменить высоту панели" title="Тяни для изменения высоты по шагам" onPointerDown={(e) => startResize(e, "height")} onPointerMove={moveResize} onPointerUp={() => { resize.current = null; }} onClick={(e) => e.stopPropagation()} />
    </div>
  );
}

/** Сигнал на панели: тащится на другую панель или в список; сброс на него — вставка перед ним. */
function PanelSignal({
  code,
  byCode,
  onEditStates,
  onDropBefore,
  onUnplace,
}: {
  code: number;
  byCode: Map<number, Signal>;
  onEditStates?: (signal: Signal) => void;
  onDropBefore: (code: number) => void;
  onUnplace: () => void;
}): ReactNode {
  const { name, mnemo } = signalLabel(code, byCode);
  const signal = byCode.get(code);
  const stateCount = signal?.StateMappings?.length ?? 0;
  const drop = useDropZone(onDropBefore);
  return (
    <tr
      className={`set-signal-row${drop.over ? " drop-before" : ""}`}
      title={`${mnemo} — перетащите на другую панель или в список набора`}
      draggable
      onDragStart={(e) => startDrag(e, code)}
      {...drop.props}
      onDrop={(e) => {
        e.stopPropagation();
        drop.props.onDrop(e);
      }}
    >
      <td>{name}</td>
      <td className="mono">{mnemo}</td>
      {onEditStates && (
        <td className="shrink">
          {signal && <button type="button" className="btn" onClick={() => onEditStates(signal)}>
            {stateCount ? `Настроить (${stateCount})` : "Настроить"}
          </button>}
        </td>
      )}
      <td className="shrink"><button
        type="button"
        className="icon-btn"
        aria-label="Снять с панели"
        title="Снять с панели"
        onClick={onUnplace}
      >
        <IconX size={12} />
      </button></td>
    </tr>
  );
}

