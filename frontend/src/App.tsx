import { Route, Routes } from "react-router";

import { AppShell } from "./components/AppShell";
import { DashboardPage } from "./pages/DashboardPage";
import { NotFoundPage } from "./pages/NotFoundPage";
import { SignInPage } from "./pages/SignInPage";
import { TenantContextPage } from "./pages/TenantContextPage";

/**
 * F1 routes (ADR 0003): sign-in, tenant context and the initial dashboard. Business
 * behavior remains backend-owned; these screens render synthetic-only content (A-002)
 * and the session flow is not yet wired to the backend contract.
 */
export function App() {
  return (
    <Routes>
      <Route element={<AppShell />}>
        <Route path="/" element={<DashboardPage />} />
        <Route path="/panel" element={<DashboardPage />} />
        <Route path="/sesion" element={<SignInPage />} />
        <Route path="/tenant" element={<TenantContextPage />} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  );
}
