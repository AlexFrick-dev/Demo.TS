import {
  createContext,
  useContext,
  useEffect,
  useState,
  type MouseEvent,
  type ReactNode,
} from "react";
import { IconChart, IconX } from "./icons";
import type { Theme } from "./theme";
import { GRID_WIDTH, WINDOW_ROWS, type SignalSetPanel } from "../api/signalSet";

/** Открытый в окне дашборд: адрес без kiosk и темы — их добавляет окно. */
interface Chart {
  url: string;
  title: string;
  panels?: SignalSetPanel[];
}

const GrafanaWindowContext = createContext<(chart: Chart) => void>(() => {});

/** Окно Grafana поверх страницы: дашборд в iframe, без меню Grafana. */
export function GrafanaWindowProvider({ children }: { children: ReactNode }) {
  const [chart, setChart] = useState<Chart | null>(null);
  return (
    <GrafanaWindowContext.Provider value={setChart}>
      {children}
      {chart && <GrafanaWindow chart={chart} onClose={() => setChart(null)} />}
    </GrafanaWindowContext.Provider>
  );
}

/**
 * Иконка-ссылка на дашборд: клик открывает окно в UI;
 * Ctrl/Shift/средняя кнопка — новая вкладка с полной Grafana, как у обычной ссылки.
 */
export function GrafanaLink({ url, title, panels }: Chart) {
  const open = useContext(GrafanaWindowContext);

  function click(e: MouseEvent) {
    e.stopPropagation();
    if (e.ctrlKey || e.metaKey || e.shiftKey || e.button !== 0) return;
    e.preventDefault();
    open({ url, title, panels });
  }

  return (
    <a
      className="icon-btn"
      href={url}
      target="_blank"
      rel="noreferrer"
      title={title}
      onClick={click}
    >
      <IconChart />
    </a>
  );
}

function GrafanaWindow({
  chart,
  onClose,
}: {
  chart: Chart;
  onClose: () => void;
}) {
  const theme = useDocumentTheme();

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === "Escape" && onClose();
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);

  const sep = chart.url.includes("?") ? "&" : "?";
  const src = `${chart.url}${sep}kiosk&theme=${theme}`;

  return (
    <div
      className="overlay"
      onMouseDown={(e) => e.target === e.currentTarget && onClose()}
    >
      <div
        className="modal grafana-window"
        role="dialog"
        aria-modal
        aria-label={chart.title}
      >
        <header className="modal-header grafana-window-header">
          <h2>{chart.title}</h2>
          <div className="header-actions">
            <a
              className="btn"
              href={chart.url}
              target="_blank"
              rel="noreferrer"
            >
              Открыть в Grafana
            </a>
            <button
              type="button"
              className="icon-btn"
              onClick={onClose}
              aria-label="Закрыть"
            >
              <IconX size={18} />
            </button>
          </div>
        </header>
        {/* key: смена темы перезагружает дашборд — Grafana читает theme только при загрузке */}
        {chart.panels?.length ? (
          <div className="grafana-set-viewport">
            <div className="grafana-set-panels" style={{ gridTemplateColumns: `repeat(${GRID_WIDTH}, minmax(0, 1fr))`, gridAutoRows: `calc(100% / ${WINDOW_ROWS})` }}>
              {chart.panels.map((panel, index) => {
                const url = new URL(src, window.location.href);
                url.pathname = url.pathname.replace(/\/d\/([^/]+)\/?$/, "/d-solo/$1/set");
                url.searchParams.set("panelId", String(index + 1));
                return <iframe key={index} src={url.href} title={panel.Title || `Панель ${index + 1}`}
                  style={{ gridColumn: `${(panel.X ?? 0) + 1} / span ${panel.Width}`, gridRow: `${(panel.Y ?? 0) + 1} / span ${panel.Height}` }} />;
              })}
            </div>
          </div>
        ) : <iframe
          key={theme}
          className="grafana-frame"
          src={src}
          title={chart.title}
        />}
      </div>
    </div>
  );
}

/** Тема UI с html[data-theme]: следит за переключателем в меню. */
function useDocumentTheme(): Theme {
  const read = (): Theme =>
    document.documentElement.dataset.theme === "dark" ? "dark" : "light";
  const [theme, setTheme] = useState<Theme>(read);
  useEffect(() => {
    const observer = new MutationObserver(() => setTheme(read()));
    observer.observe(document.documentElement, {
      attributes: true,
      attributeFilter: ["data-theme"],
    });
    return () => observer.disconnect();
  }, []);
  return theme;
}
