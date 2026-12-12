import { Route, Routes } from "react-router";

import { AppShell } from "./components/AppShell";
import { DashboardPage } from "./pages/DashboardPage";
import { BandsPage, OperationsPage, OrganizationPage, ResultsPage, ValuationPage } from "./pages/DomainPages";
import { NotFoundPage } from "./pages/NotFoundPage";
import { SignInPage } from "./pages/SignInPage";
import { TenantContextPage } from "./pages/TenantContextPage";
import { AccountPage, AdministrationPage, CatalogsPage, CompanyPage } from "./pages/WorkspacePages";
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
          {/* The operations screen owns the payroll, benefit and performance panels; benefits and
              performance keep their own routes so each menu entry keeps a distinct destination. */}
          <Route path="/beneficios" element={<OperationsPage />} />
          <Route path="/desempeno" element={<OperationsPage />} />
          {/* F5: the sections that were still Razor-only read screens. F6: the link and glossary
              sections keep their own deep link so each menu entry has a distinct destination and
              its own read policy, while one screen renders all four catalog sections. */}
          <Route path="/cuenta" element={<AccountPage />} />
          <Route path="/empresa" element={<CompanyPage />} />
          <Route path="/administracion" element={<AdministrationPage />} />
          <Route path="/catalogos" element={<CatalogsPage />} />
          <Route path="/catalogos/enlaces" element={<CatalogsPage />} />
          <Route path="/catalogos/glosario" element={<CatalogsPage />} />
          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Routes>
    </SessionProvider>
  );
}
