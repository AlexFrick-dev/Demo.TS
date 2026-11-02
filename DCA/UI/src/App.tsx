import { BrowserRouter, Link, Navigate, Route, Routes } from 'react-router-dom';
import { TechnologyPage } from './references/TechnologyPage';
import { TechnologicalOperationPage } from './references/TechnologicalOperationPage';
import { TechnologicalParameterPage } from './references/TechnologicalParameterPage';
import { UnitMeasurePage } from './references/UnitMeasurePage';
import { UnitPage } from './references/UnitPage';
import { UnitTypePage } from './references/UnitTypePage';
import { ConfirmProvider } from './ui/confirm';
import { Layout } from './ui/Layout';
import { ToastProvider } from './ui/toast';

// basename = base из vite.config.ts; F5 на любом маршруте отдаёт index.html (fallback в ModuleConfiguration).
const basename = import.meta.env.BASE_URL.replace(/\/$/, '');

export function App() {
  return (
    <BrowserRouter basename={basename}>
      <ToastProvider>
        <ConfirmProvider>
          <Routes>
            <Route element={<Layout />}>
              <Route index element={<Navigate to="/references/unit-measures" replace />} />
              <Route path="references">
                <Route path="unit-measures" element={<UnitMeasurePage />} />
                <Route path="unit-types" element={<UnitTypePage />} />
                <Route path="units" element={<UnitPage />} />
                <Route path="technological-parameters" element={<TechnologicalParameterPage />} />
                <Route path="technological-operations" element={<TechnologicalOperationPage />} />
                <Route path="technology" element={<TechnologyPage />} />
              </Route>
              <Route path="*" element={<NotFound />} />
            </Route>
          </Routes>
        </ConfirmProvider>
      </ToastProvider>
    </BrowserRouter>
  );
}

function NotFound() {
  return (
    <div className="empty">
      <div className="empty-title">Страница не найдена</div>
      <Link to="/">На главную</Link>
    </div>
  );
}
