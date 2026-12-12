import { Route, Routes } from "react-router";

import { AppShell } from "./components/AppShell";
import { DashboardPage } from "./pages/DashboardPage";
import {
  BandsPage,
  OperationsPage,
  OrganizationPage,
  ResultsPage,
  ValuationPage,
} from "./pages/DomainPages";
import { AccessDeniedPage } from "./pages/AccessDeniedPage";
import { NotFoundPage } from "./pages/NotFoundPage";
import { PrivacyPage } from "./pages/PrivacyPage";
import { ReferenceDataPage } from "./pages/ReferenceDataPage";
import { RegisterPage } from "./pages/RegisterPage";
import { SignInPage } from "./pages/SignInPage";
import { TenantContextPage } from "./pages/TenantContextPage";
import { DocumentsPage, ImportsPage, OnboardingPage } from "./pages/Phase7Pages";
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
          {/* R-ACC: trial self-registration, reached from the session screen. */}
          <Route path="/registro" element={<RegisterPage />} />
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
          {/* F7: the company onboarding flow, the two staged imports and the document section. */}
          <Route path="/empresa/onboarding" element={<OnboardingPage />} />
          <Route path="/importaciones" element={<ImportsPage />} />
          <Route path="/documentos" element={<DocumentsPage />} />
          {/* R-83: the reference-data screen that replaces the retired Razor page; R-ACC: the
              denied-access explanation and the static privacy note. */}
          <Route path="/referencia" element={<ReferenceDataPage />} />
          <Route path="/acceso-denegado" element={<AccessDeniedPage />} />
          <Route path="/privacidad" element={<PrivacyPage />} />
          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Routes>
    </SessionProvider>
  );
}
