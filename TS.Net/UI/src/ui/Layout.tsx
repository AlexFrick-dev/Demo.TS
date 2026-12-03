import { useState, type ReactNode } from 'react';
import { NavLink, Outlet } from 'react-router-dom';
import { IconActivity, IconFactory, IconFolder, IconLayers, IconMoon, IconPanel, IconServer, IconSigma, IconSun } from './icons';
import { useTheme } from './theme';

interface NavItem {
  /** Маршрут; null — экран ещё не сделан. */
  to: string | null;
  label: string;
  icon: ReactNode;
}

// Порядок заведения: сервер, затем его сигналы — см. doc/domain/ts/README.md.
const references: NavItem[] = [
  { to: '/references/opc-servers', label: 'Серверы OPC UA', icon: <IconServer /> },
  { to: '/references/signals', label: 'Сигналы', icon: <IconActivity /> },
  { to: '/references/templates', label: 'Шаблоны сигналов', icon: <IconFolder /> },
  { to: '/references/measurements', label: 'Измерения', icon: <IconSigma /> },
];

const views: NavItem[] = [
  { to: '/overview', label: 'Схема работы', icon: <IconFactory /> },
  { to: '/sets', label: 'Наборы сигналов', icon: <IconLayers /> },
];

function NavEntry({ item }: { item: NavItem }) {
  const content = (
    <>
      {item.icon}
      <span>{item.label}</span>
      {item.to === null && <span className="nav-soon">скоро</span>}
    </>
  );

  if (item.to === null)
    return (
      <span className="nav-item disabled" aria-disabled>
        {content}
      </span>
    );

  return (
    <NavLink to={item.to} title={item.label} className={({ isActive }) => `nav-item${isActive ? ' active' : ''}`}>
      {content}
    </NavLink>
  );
}

const COLLAPSED_KEY = 'ts.sidebar.collapsed';

function readCollapsed() {
  try {
    return localStorage.getItem(COLLAPSED_KEY) === '1';
  } catch {
    return false;
  }
}

/** Каркас приложения: сайдбар и область страницы. Сайдбар сворачивается до иконок — место под рабочие таблицы. */
export function Layout() {
  const [collapsed, setCollapsed] = useState(readCollapsed);
  const { theme, toggle: toggleTheme } = useTheme();
  const themeLabel = theme === 'dark' ? 'Светлая тема' : 'Тёмная тема';

  function toggle() {
    setCollapsed((c) => {
      try {
        localStorage.setItem(COLLAPSED_KEY, c ? '0' : '1');
      } catch {
        // без хранилища состояние живёт до перезагрузки
      }
      return !c;
    });
  }

  return (
    <div className={collapsed ? 'shell collapsed' : 'shell'}>
      <aside className="sidebar">
        <div className="brand">
          <div className="brand-mark">TS</div>
          <div>
            <div className="brand-name">Demo.MES.TS</div>
            <div className="brand-sub">Стенд TS</div>
          </div>
        </div>

        <nav>
          <div className="nav-group-title">Справочники</div>
          {references.map((item) => (
            <NavEntry key={item.label} item={item} />
          ))}
          <div className="nav-group-title">Наблюдение</div>
          {views.map((item) => (
            <NavEntry key={item.label} item={item} />
          ))}
        </nav>

        <div className="sidebar-footer">
          <button type="button" className="nav-item" onClick={toggleTheme} title={themeLabel}>
            {theme === 'dark' ? <IconSun /> : <IconMoon />}
            <span>{themeLabel}</span>
          </button>
          <button type="button" className="nav-item" onClick={toggle} title={collapsed ? 'Показать панель' : 'Скрыть панель'}>
            <IconPanel />
            <span>Скрыть</span>
          </button>
          <div className="sidebar-note">Сбор рядов · ts</div>
        </div>
      </aside>

      <main className="main">
        <Outlet />
      </main>
    </div>
  );
}

interface PageHeaderProps {
  section: string;
  title: string;
  subtitle?: string;
  actions?: ReactNode;
}

export function PageHeader({ section, title, subtitle, actions }: PageHeaderProps) {
  return (
    <header className="page-header">
      <div>
        <div className="breadcrumb">{section}</div>
        <h1 className="page-title">{title}</h1>
        {subtitle && <p className="page-sub">{subtitle}</p>}
      </div>
      {actions}
    </header>
  );
}
