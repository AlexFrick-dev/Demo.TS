import { BrowserRouter, Link, Navigate, Route, Routes } from "react-router-dom";
import { MeasurementPage } from "./references/MeasurementPage";
import { OpcServerPage } from "./references/OpcServerPage";
import { SignalPage } from "./references/SignalPage";
import { SignalSetPage } from "./references/SignalSetPage";
import { SignalTemplatePage } from "./references/SignalTemplatePage";
import { ConfirmProvider } from "./ui/confirm";
import { GrafanaWindowProvider } from "./ui/grafana";
import { Layout } from "./ui/Layout";
import { ToastProvider } from "./ui/toast";

// basename = base из vite.config.ts; F5 на любом маршруте отдаёт index.html (fallback в ModuleConfiguration).
const basename = import.meta.env.BASE_URL.replace(/\/$/, "");

export function App() {
  return (
    <BrowserRouter basename={basename}>
      <ToastProvider>
        <ConfirmProvider>
          <GrafanaWindowProvider>
            <Routes>
              <Route element={<Layout />}>
                <Route
                  index
                  element={<Navigate to="/references/signals" replace />}
                />
                <Route path="references">
                  <Route path="opc-servers" element={<OpcServerPage />} />
                  <Route path="signals" element={<SignalPage />} />
                  <Route path="templates" element={<SignalTemplatePage />} />
                  <Route path="measurements" element={<MeasurementPage />} />
                </Route>
                <Route path="sets" element={<SignalSetPage />} />
                <Route path="*" element={<NotFound />} />
              </Route>
            </Routes>
          </GrafanaWindowProvider>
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
