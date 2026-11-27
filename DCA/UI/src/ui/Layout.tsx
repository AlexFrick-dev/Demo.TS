import type { ReactNode } from 'react';
import { NavLink, Outlet } from 'react-router-dom';
import { IconCog, IconFactory, IconGauge, IconLayers, IconMoon, IconRuler, IconSigma, IconSun } from './icons';
import { useTheme } from './theme';

interface NavItem {
  /** Маршрут; null — экран ещё не сделан. */
  to: string | null;
  label: string;
  icon: ReactNode;
}

// Порядок заведения: справочники, затем связи — см. doc/domain/dca/README.md.
const references: NavItem[] = [
  { to: '/references/unit-measures', label: 'Единицы измерения', icon: <IconRuler /> },
  { to: '/references/unit-types', label: 'Типы подразделений', icon: <IconLayers /> },
  { to: '/references/units', label: 'Подразделения', icon: <IconFactory /> },
  { to: '/references/technological-parameters', label: 'Параметры', icon: <IconGauge /> },
  { to: '/references/technological-operations', label: 'Технологические операции', icon: <IconCog /> },
  { to: '/references/technology', label: 'Технология', icon: <IconSigma /> },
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
    <NavLink to={item.to} className={({ isActive }) => `nav-item${isActive ? ' active' : ''}`}>
      {content}
    </NavLink>
  );
}

/** Каркас приложения: сайдбар и область страницы. */
export function Layout() {
  const { theme, toggle: toggleTheme } = useTheme();
  const themeLabel = theme === 'dark' ? 'Светлая тема' : 'Тёмная тема';

  return (
    <div className="shell">
      <aside className="sidebar">
        <div className="brand">
          <div className="brand-mark">TS</div>
          <div>
            <div className="brand-name">Demo.MES.TS</div>
            <div className="brand-sub">Стенд DCA</div>
          </div>
        </div>

        <nav>
          <div className="nav-group-title">Справочники</div>
          {references.map((item) => (
            <NavEntry key={item.label} item={item} />
          ))}
        </nav>

        <div className="sidebar-footer">
          <button type="button" className="nav-item" onClick={toggleTheme} title={themeLabel}>
            {theme === 'dark' ? <IconSun /> : <IconMoon />}
            <span>{themeLabel}</span>
          </button>
          <div className="sidebar-note">Модель производства · dca</div>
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
