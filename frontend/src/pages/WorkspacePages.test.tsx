import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { MemoryRouter, useLocation } from "react-router";
import { beforeEach, describe, expect, it } from "vitest";

import { AccountPage, AdministrationPage, CatalogsPage, CompanyPage } from "./WorkspacePages";
import { SessionProvider } from "../session/SessionContext";
import { runAxe } from "../test/axe";
import { server } from "../test/mocks/server";
import { setSyntheticSessionOverrides, setSyntheticSignedIn } from "../test/mocks/handlers";

const base = "http://localhost:3000";

function CurrentPath() {
  const { pathname } = useLocation();
  return <output data-testid="current-path">{pathname}</output>;
}

function renderPage(page: React.ReactNode, initialPath = "/") {
  return render(
    <MemoryRouter initialEntries={[initialPath]}>
      <SessionProvider>
        <CurrentPath />
        {page}
      </SessionProvider>
    </MemoryRouter>,
  );
}

/**
 * F5 workspace read screens. Every assertion runs against the synthetic fixtures and synthetic API
 * mocks (A-002); no real tenant, credential or personal data is involved. The global test setup
 * resets the synthetic session after each test, so overrides never leak between cases.
 */
describe("F5 workspace pages", () => {
  beforeEach(() => setSyntheticSignedIn(true));

  it("renders the account summary with the effective permissions of the session", async () => {
    const user = userEvent.setup();
    const { container } = renderPage(<AccountPage />);

    // The header renders before the session resolves, so the first await must wait for session
    // data; waiting on the heading alone leaves a race against the session fetch.
    expect(
      await screen.findByText("Usuario sintético", undefined, { timeout: 5000 }),
    ).toBeInTheDocument();
    expect(screen.getByRole("heading", { level: 1, name: "Mi cuenta" })).toBeInTheDocument();
    expect(screen.getByText("TenantAdmin")).toBeInTheDocument();
    expect(screen.getByText("1000")).toBeInTheDocument();
    expect(screen.getByText("Cliente")).toBeInTheDocument();
    expect(screen.getByRole("rowheader", { name: "Departments.Manage" })).toBeInTheDocument();
    expect(screen.getByText("Gestionar los departamentos.")).toBeInTheDocument();
    // R-ACC: the account screen now reads the server profile and offers the two credential forms.
    expect(await screen.findByText("usuario@example.invalid")).toBeInTheDocument();
    await user.click(screen.getByRole("tab", { name: "Seguridad" }));
    expect(screen.getByRole("heading", { level: 2, name: "Cambio de correo electrónico" })).toBeInTheDocument();
    expect(
      screen.getByRole("heading", { level: 2, name: "Cambio de contraseña" }),
    ).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("announces the signed-out state instead of the account data", async () => {
    setSyntheticSignedIn(false);

    const { container } = renderPage(<AccountPage />);

    expect(await screen.findByText(/No hay una sesión iniciada/)).toBeInTheDocument();
    expect(screen.queryByRole("table")).not.toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("renders the company profile and its salary scales", async () => {
    const user = userEvent.setup();
    const { container } = renderPage(<CompanyPage />);

    expect(await screen.findByText("Empresa sintética")).toBeInTheDocument();
    expect(screen.getByText("Sector sintético")).toBeInTheDocument();
    expect(screen.getByText("Producto sintético")).toBeInTheDocument();
    await user.click(screen.getByRole("tab", { name: /Escalas/ }));
    expect(
      screen.getByRole("table", { name: /Escalas salariales configuradas/ }),
    ).toBeInTheDocument();
    expect(screen.getByRole("rowheader", { name: "Administrativo" })).toBeInTheDocument();
    expect(screen.getByRole("rowheader", { name: "Taller" })).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("announces a 403 company error through the shared alert banner", async () => {
    server.use(
      http.get(`${base}/api/v1/company`, () =>
        HttpResponse.json({ title: "Prohibido", status: 403 }, { status: 403 }),
      ),
    );

    renderPage(<CompanyPage />);

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "No tiene permisos para esta sección.",
    );
  });

  it("shows the read-only banner for a reference tenant", async () => {
    setSyntheticSessionOverrides({ isReference: true });

    const { container } = renderPage(<CompanyPage />);

    expect(await screen.findByText(/Contexto de referencia: solo lectura/)).toBeInTheDocument();
    expect(screen.queryByRole("button")).not.toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("renders the tenant users with role, status and trial end date", async () => {
    const { container } = renderPage(<AdministrationPage />);

    expect(
      await screen.findByRole("heading", { level: 1, name: "Administración de usuarios" }),
    ).toBeInTheDocument();
    // The heading renders before the users read resolves; the table waits for the mock response.
    expect(
      await screen.findByRole("table", { name: /Usuarios del tenant/ }, { timeout: 5000 }),
    ).toBeInTheDocument();
    expect(screen.getAllByRole("columnheader").map((header) => header.textContent)).toEqual([
      "Correo",
      "Rol",
      "Estado",
      "Prueba",
      "Fin de prueba",
      "Acciones",
    ]);
    expect(screen.getByText("Administrador del tenant")).toBeInTheDocument();
    expect(screen.getByRole("cell", { name: "Prueba" })).toBeInTheDocument();

    const adminRow = screen
      .getByRole("rowheader", { name: "usuario@example.invalid" })
      .closest("tr");
    expect(adminRow).toHaveTextContent("Activo");
    expect(adminRow).toHaveTextContent("No");
    expect(adminRow).toHaveTextContent("—");

    const trialRow = screen
      .getByRole("rowheader", { name: "prueba@example.invalid" })
      .closest("tr");
    expect(trialRow).toHaveTextContent("Sí");
    expect(trialRow).toHaveTextContent(/2027/);

    expect(screen.queryByText(/password/i)).not.toBeInTheDocument();
    expect(screen.queryByText(/hash/i)).not.toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("renders catalog tabs synchronized with their routes and shared catalogs above them", async () => {
    const user = userEvent.setup();
    const { container } = renderPage(<CatalogsPage />, "/catalogos/enlaces");

    expect(
      await screen.findByRole("heading", { level: 1, name: "Catálogos" }),
    ).toBeInTheDocument();
    expect(
      await screen.findByRole("table", { name: /Catálogos compartidos de solo lectura/ }),
    ).toBeInTheDocument();
    expect(
      screen.getByRole("table", { name: /Enlaces del tenant, con acciones/ }),
    ).toBeInTheDocument();
    expect(screen.getByRole("rowheader", { name: "Competencia sintética" })).toBeInTheDocument();
    expect(screen.getByText("Productos y servicios")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "https://example.invalid/recurso" })).toHaveAttribute(
      "href",
      "https://example.invalid/recurso",
    );
    expect(screen.queryByRole("rowheader", { name: "documento-sintetico.pdf" })).not.toBeInTheDocument();
    expect(screen.getByTestId("current-path")).toHaveTextContent("/catalogos/enlaces");
    await user.click(screen.getByRole("tab", { name: /Glosario/ }));
    expect(screen.getByTestId("current-path")).toHaveTextContent("/catalogos/glosario");
    expect(screen.getByRole("table", { name: /Términos y definiciones del tenant/ })).toBeInTheDocument();
    expect(screen.getByRole("rowheader", { name: "Término sintético" })).toBeInTheDocument();
    expect(screen.getByText("Definición sintética.")).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  /**
   * The link address is tenant-editable data. Only an absolute http/https URL may become an
   * anchor, so a stored `javascript:` value can never produce a script-executing href.
   */
  it("renders a non-http link address as text instead of an anchor", async () => {
    server.use(
      http.get("http://localhost:3000/api/v1/catalogs/links", () =>
        HttpResponse.json([
          {
            id: 301,
            title: "Enlace no seguro sintético",
            url: "javascript:alert(1)",
            isActive: true,
            updatedAt: "2026-12-12T00:00:00Z",
          },
        ]),
      ),
    );

    const { container } = renderPage(<CatalogsPage />, "/catalogos/enlaces");

    expect(
      await screen.findByRole("rowheader", { name: "Enlace no seguro sintético" }),
    ).toBeInTheDocument();
    expect(screen.queryByRole("link", { name: "javascript:alert(1)" })).not.toBeInTheDocument();
    expect(screen.getByText("javascript:alert(1)")).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });
});
