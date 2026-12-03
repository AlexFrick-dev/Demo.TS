import { BrowserRouter, Link, Navigate, Route, Routes } from "react-router-dom";
import { OverviewPage } from "./OverviewPage";
import { MeasurementPage } from "./references/MeasurementPage";
import { OpcServerPage } from "./references/OpcServerPage";
import { SignalPage } from "./references/SignalPage";
import { SignalSetPage } from "./references/SignalSetPage";
import { SignalTemplatePage } from "./references/SignalTemplatePage";
import { ConfirmProvider } from "./ui/confirm";
import { GrafanaWindowProvider } from "./ui/grafana";
import { Layout } from "./ui/Layout";
import { ToastProvider } from "./ui/toast";

// F5 на любом маршруте отдаёт index.html (MapFallbackToFile в Ts.Api).

export function App() {
  return (
    <BrowserRouter>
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
                <Route path="overview" element={<OverviewPage />} />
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
