import { Route, Routes } from "react-router";

import { AppShell } from "./components/AppShell";
import { DashboardPage } from "./pages/DashboardPage";
import { BandsPage, OperationsPage, OrganizationPage, ResultsPage, ValuationPage } from "./pages/DomainPages";
import { NotFoundPage } from "./pages/NotFoundPage";
import { SignInPage } from "./pages/SignInPage";
import { TenantContextPage } from "./pages/TenantContextPage";
import { SessionProvider } from "./session/SessionContext";

export function App() {
  return (
    <SessionProvider>
      <Routes>
        <Route element={<AppShell />}>
          <Route path="/" element={<DashboardPage />} />
          <Route path="/panel" element={<DashboardPage />} />
          <Route path="/sesion" element={<SignInPage />} />
          <Route path="/tenant" element={<TenantContextPage />} />
          <Route path="/estructura" element={<OrganizationPage />} />
          <Route path="/valoracion" element={<ValuationPage />} />
          <Route path="/bandas" element={<BandsPage />} />
          <Route path="/resultados" element={<ResultsPage />} />
          <Route path="/operaciones" element={<OperationsPage />} />
          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Routes>
    </SessionProvider>
  );
}
