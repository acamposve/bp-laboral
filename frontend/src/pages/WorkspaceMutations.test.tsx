import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it } from "vitest";

import { mutationMessage } from "../api/commands";
import { AdministrationPage, CatalogsPage, CompanyPage } from "./WorkspacePages";
import { SessionProvider } from "../session/SessionContext";
import { runAxe } from "../test/axe";
import { server } from "../test/mocks/server";
import { setSyntheticSessionOverrides, setSyntheticSignedIn } from "../test/mocks/handlers";

const base = "http://localhost:3000";

function renderPage(page: React.ReactNode) {
  return render(
    <MemoryRouter>
      <SessionProvider>{page}</SessionProvider>
    </MemoryRouter>,
  );
}

/**
 * F6 write panels for the workspace screens. Every case runs against the synthetic fixtures and
 * synthetic API mocks (A-002). The assertions pin that the browser only sends what the tenant
 * configured: points as integers, money as its decimal string and enums as their numeric wire
 * value — no band, gap or overlap is ever computed in the client.
 */
describe("F6 company mutations", () => {
  beforeEach(() => setSyntheticSignedIn(true));

  it("sends the trimmed company name with the CSRF token", async () => {
    const user = userEvent.setup();
    let sent: unknown = null;
    let csrf: string | null = null;
    server.use(
      http.put(`${base}/api/v1/company/name`, async ({ request }) => {
        csrf = request.headers.get("x-csrf-token");
        sent = await request.json();
        return HttpResponse.json({
          companyId: 500,
          name: "Empresa sintética renombrada",
          sectors: ["Sector sintético"],
          productServices: ["Producto sintético"],
          scales: [],
        });
      }),
    );

    const { container } = renderPage(<CompanyPage />);
    await user.click(await screen.findByRole("button", { name: "Editar nombre" }));
    const input = await screen.findByLabelText(/Nombre de la empresa/, { selector: "input" });
    await user.clear(input);
    await user.type(input, "  Empresa sintética renombrada  ");
    await user.click(screen.getByRole("button", { name: "Guardar nombre" }));

    expect(await screen.findByText("Nombre de la empresa actualizado.")).toBeInTheDocument();
    expect(sent).toEqual({ name: "Empresa sintética renombrada" });
    expect(csrf).toBe("synthetic-csrf-token");
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("sends integer points and the money as a decimal string", async () => {
    const user = userEvent.setup();
    let sent: unknown = null;
    let category: string | null = null;
    server.use(
      http.put(`${base}/api/v1/company/scales/:category`, async ({ request, params }) => {
        category = String(params.category);
        sent = await request.json();
        return HttpResponse.json({
          companyId: 500,
          name: "Empresa sintética",
          sectors: ["Sector sintético"],
          productServices: ["Producto sintético"],
          scales: [{ category: "Administrative", bandCount: 1, fromPoints: 0, toPoints: 100 }],
        });
      }),
    );

    const { container } = renderPage(<CompanyPage />);
    await user.click(await screen.findByRole("tab", { name: /Escalas/ }));
    await user.click(await screen.findByRole("button", { name: "Editar escala salarial" }));

    await user.type(screen.getByLabelText(/Desde \(puntos\)/), "0");
    await user.type(screen.getByLabelText(/Hasta \(puntos\)/), "100");
    await user.type(screen.getByLabelText(/Salario mensual/), "1500.50");
    await user.click(screen.getByRole("button", { name: "Guardar escala salarial" }));

    expect(await screen.findByText("Escala salarial actualizada.")).toBeInTheDocument();
    // Money stays a decimal string: a `Number()` conversion would send 1500.5 instead.
    expect(sent).toEqual({
      bands: [{ fromPoints: 0, toPoints: 100, monthlySalary: "1500.50" }],
    });
    expect(category).toBe("1");
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("shows the sanitized 400 alert and never evaluates the stored scale client-side", async () => {
    const user = userEvent.setup();
    let submitted = false;
    server.use(
      http.put(`${base}/api/v1/company/scales/:category`, () => {
        submitted = true;
        return HttpResponse.json(
          {
            title: "Escala no válida",
            status: 400,
            detail: "Los tramos no son contiguos: hay un hueco entre 100 y 200.",
          },
          { status: 400 },
        );
      }),
    );

    const { container } = renderPage(<CompanyPage />);
    await user.click(await screen.findByRole("tab", { name: /Escalas/ }));
    await user.click(await screen.findByRole("button", { name: "Editar escala salarial" }));

    await user.type(screen.getByLabelText(/Desde \(puntos\)/), "0");
    await user.type(screen.getByLabelText(/Hasta \(puntos\)/), "100");
    await user.type(screen.getByLabelText(/Salario mensual/), "900");
    await user.click(screen.getByRole("button", { name: "Guardar escala salarial" }));

    // The client validates presence and format only, so the request does reach the server.
    expect(submitted).toBe(true);
    // Neither the server detail nor a client-side gap/overlap rule is rendered: the only alert is
    // the shared banner with the message derived from the status code.
    const alerts = await screen.findAllByRole("alert");
    expect(alerts).toHaveLength(1);
    expect(alerts[0]).toHaveTextContent(mutationMessage(400));
    expect(screen.queryByText(/no son contiguos/i)).not.toBeInTheDocument();
    expect(container.querySelectorAll(".field-error")).toHaveLength(0);
    expect((await runAxe(container)).violations).toEqual([]);
  });
});

describe("F6 user mutations", () => {
  beforeEach(() => setSyntheticSignedIn(true));

  it("creates a user with a numeric role and clears the password field", async () => {
    const user = userEvent.setup();
    let sent: unknown = null;
    let csrf: string | null = null;
    server.use(
      http.post(`${base}/api/v1/users`, async ({ request }) => {
        csrf = request.headers.get("x-csrf-token");
        sent = await request.json();
        return HttpResponse.json({
          id: 3,
          email: "nuevo@example.invalid",
          role: "Customer",
          status: "Active",
          isTrial: false,
          trialEndsAtUtc: null,
        });
      }),
    );

    const { container } = renderPage(<AdministrationPage />);
    await screen.findByRole("table", { name: /Usuarios del tenant/ });
    await user.click(await screen.findByRole("button", { name: "+ Nuevo usuario" }));
    const group = within(screen.getByRole("dialog", { name: "Nuevo usuario" }));

    await user.type(group.getByLabelText(/Correo electrónico/), "nuevo@example.invalid");
    await user.selectOptions(group.getByLabelText(/Rol/), "2");
    const passwordInput = group.getByLabelText(/Contraseña inicial/);
    expect(passwordInput).toHaveAttribute("type", "password");
    await user.type(passwordInput, "Synthetic-Pass-123!");
    await user.click(group.getByRole("button", { name: "Crear usuario" }));

    expect(await screen.findByText("Usuario creado.")).toBeInTheDocument();
    expect(sent).toEqual({
      email: "nuevo@example.invalid",
      role: 2,
      password: "Synthetic-Pass-123!",
    });
    expect(csrf).toBe("synthetic-csrf-token");
    expect(passwordInput).toHaveValue("");
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("edits a user with the role and the status as numbers and keeps the password empty", async () => {
    const user = userEvent.setup();
    let sent: unknown = null;
    server.use(
      http.put(`${base}/api/v1/users/:userId`, async ({ request }) => {
        sent = await request.json();
        return HttpResponse.json({
          id: 2,
          email: "prueba2@example.invalid",
          role: "Trial",
          status: "Inactive",
          isTrial: true,
          trialEndsAtUtc: "2027-01-11T00:00:00Z",
        });
      }),
    );

    const { container } = renderPage(<AdministrationPage />);
    await screen.findByRole("table", { name: /Usuarios del tenant/ });
    const row = screen.getByRole("rowheader", { name: "prueba@example.invalid" }).closest("tr");
    await user.click(await within(row as HTMLElement).findByRole("button", { name: "Editar" }));
    const group = within(
      screen.getByRole("dialog", { name: "Editar usuario · prueba@example.invalid" }),
    );

    const emailInput = group.getByLabelText(/Correo electrónico/);
    expect(emailInput).toHaveValue("prueba@example.invalid");
    await user.clear(emailInput);
    await user.type(emailInput, "prueba2@example.invalid");
    expect(group.getByLabelText(/Rol/)).toHaveValue("1");
    await user.selectOptions(group.getByLabelText(/Estado/), "2");
    // The password is never prefilled and an untouched field is not resent.
    expect(group.getByLabelText(/Nueva contraseña \(opcional\)/)).toHaveValue("");
    await user.click(group.getByRole("button", { name: "Guardar cambios" }));

    expect(await group.findByText("Usuario actualizado.")).toBeInTheDocument();
    expect(sent).toEqual({ email: "prueba2@example.invalid", role: 1, status: 2 });
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("deactivates a user through the deactivate command", async () => {
    const user = userEvent.setup();
    let path: string | null = null;
    server.use(
      http.post(`${base}/api/v1/users/:userId/deactivate`, ({ request }) => {
        path = new URL(request.url).pathname;
        return HttpResponse.json({
          id: 1,
          email: "usuario@example.invalid",
          role: "TenantAdmin",
          status: "Inactive",
          isTrial: false,
          trialEndsAtUtc: null,
        });
      }),
    );

    const { container } = renderPage(<AdministrationPage />);
    await screen.findByRole("table", { name: /Usuarios del tenant/ });
    const row = screen.getByRole("rowheader", { name: "usuario@example.invalid" }).closest("tr");
    await user.click(await within(row as HTMLElement).findByRole("button", { name: "Desactivar" }));

    expect(await screen.findByText("Usuario desactivado.")).toBeInTheDocument();
    expect(path).toBe("/api/v1/users/1/deactivate");
    expect((await runAxe(container)).violations).toEqual([]);
  });
});

describe("F6 catalog mutations", () => {
  beforeEach(() => setSyntheticSignedIn(true));

  it("creates an interest link", async () => {
    const user = userEvent.setup();
    let sent: unknown = null;
    server.use(
      http.post(`${base}/api/v1/catalogs/links`, async ({ request }) => {
        sent = await request.json();
        return HttpResponse.json({
          id: 301,
          title: "Enlace nuevo",
          url: "https://example.invalid/nuevo",
          isActive: true,
          updatedAt: "2026-12-12T00:00:00Z",
        });
      }),
    );

    const { container } = renderPage(<CatalogsPage />);
    await screen.findByRole("table", { name: /Enlaces del tenant/ });
    await user.click(await screen.findByRole("button", { name: "+ Nuevo enlace" }));
    const group = within(screen.getByRole("dialog", { name: "Nuevo enlace de interés" }));

    await user.type(group.getByLabelText(/Título del enlace/), "  Enlace nuevo  ");
    await user.type(group.getByLabelText(/URL del enlace/), "https://example.invalid/nuevo");
    await user.click(group.getByRole("button", { name: "Crear enlace" }));

    expect(await screen.findByText("Enlace creado.")).toBeInTheDocument();
    expect(sent).toEqual({ title: "Enlace nuevo", url: "https://example.invalid/nuevo" });
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("deactivates an interest link through the 204 command", async () => {
    const user = userEvent.setup();
    let path: string | null = null;
    let csrf: string | null = null;
    server.use(
      http.post(`${base}/api/v1/catalogs/links/:linkId/deactivate`, ({ request }) => {
        path = new URL(request.url).pathname;
        csrf = request.headers.get("x-csrf-token");
        // Active-only read model: 204 with no body.
        return new HttpResponse(null, { status: 204 });
      }),
    );

    const { container } = renderPage(<CatalogsPage />);
    await screen.findByRole("table", { name: /Enlaces del tenant/ });
    const row = screen.getByRole("rowheader", { name: "Enlace sintético" }).closest("tr");
    await user.click(await within(row as HTMLElement).findByRole("button", { name: "Desactivar" }));

    expect(await screen.findByText("Enlace desactivado.")).toBeInTheDocument();
    expect(path).toBe("/api/v1/catalogs/links/300/deactivate");
    expect(csrf).toBe("synthetic-csrf-token");
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("adds a glossary term", async () => {
    const user = userEvent.setup();
    let sent: unknown = null;
    server.use(
      http.post(`${base}/api/v1/catalogs/glossary`, async ({ request }) => {
        sent = await request.json();
        return HttpResponse.json({
          id: 401,
          term: "Término nuevo",
          definition: "Definición nueva.",
          isActive: true,
          updatedAt: "2026-12-12T00:00:00Z",
        });
      }),
    );

    const { container } = renderPage(<CatalogsPage />);
    await screen.findByRole("table", { name: /Enlaces del tenant/ });
    await user.click(screen.getByRole("tab", { name: /Glosario/ }));
    await user.click(await screen.findByRole("button", { name: "+ Agregar término" }));
    const group = within(screen.getByRole("dialog", { name: "Nuevo término del glosario" }));

    await user.type(group.getByLabelText(/Término/), "Término nuevo");
    await user.type(group.getByLabelText(/Definición/), "Definición nueva.");
    await user.click(group.getByRole("button", { name: "Agregar término" }));

    expect(await screen.findByText("Término agregado al glosario.")).toBeInTheDocument();
    expect(sent).toEqual({ term: "Término nuevo", definition: "Definición nueva." });
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("deactivates a glossary term through the 204 command", async () => {
    const user = userEvent.setup();
    let path: string | null = null;
    server.use(
      http.post(`${base}/api/v1/catalogs/glossary/:entryId/deactivate`, ({ request }) => {
        path = new URL(request.url).pathname;
        // Active-only read model: 204 with no body.
        return new HttpResponse(null, { status: 204 });
      }),
    );

    const { container } = renderPage(<CatalogsPage />);
    await screen.findByRole("table", { name: /Enlaces del tenant/ });
    await user.click(screen.getByRole("tab", { name: /Glosario/ }));
    const row = screen.getByRole("rowheader", { name: "Término sintético" }).closest("tr");
    await user.click(await within(row as HTMLElement).findByRole("button", { name: "Desactivar" }));

    expect(await screen.findByText("Término desactivado.")).toBeInTheDocument();
    expect(path).toBe("/api/v1/catalogs/glossary/400/deactivate");
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("announces a duplicate glossary term as an accessible 409 alert", async () => {
    const user = userEvent.setup();
    server.use(
      http.post(`${base}/api/v1/catalogs/glossary`, () =>
        HttpResponse.json(
          { title: "Término duplicado", status: 409, detail: "El término ya existe." },
          { status: 409 },
        ),
      ),
    );

    const { container } = renderPage(<CatalogsPage />);
    await screen.findByRole("table", { name: /Enlaces del tenant/ });
    await user.click(screen.getByRole("tab", { name: /Glosario/ }));
    await user.click(await screen.findByRole("button", { name: "+ Agregar término" }));
    const group = within(screen.getByRole("dialog", { name: "Nuevo término del glosario" }));

    await user.type(group.getByLabelText(/Término/), "Término sintético");
    await user.type(group.getByLabelText(/Definición/), "Otra definición.");
    await user.click(group.getByRole("button", { name: "Agregar término" }));

    expect(await screen.findByRole("alert")).toHaveTextContent(mutationMessage(409));
    expect(screen.queryByText(/El término ya existe/)).not.toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });
});

describe("F6 write authorization", () => {
  beforeEach(() => setSyntheticSignedIn(true));

  it("offers no submit button and explains the read-only tenant", async () => {
    const user = userEvent.setup();
    setSyntheticSessionOverrides({ isReadOnly: true, isReference: true });

    const company = renderPage(<CompanyPage />);
    await user.click(await company.findByRole("tab", { name: /Escalas/ }));
    await company.findByRole("table", { name: /Escalas salariales configuradas/ });
    expect(company.queryByRole("button", { name: "Guardar nombre" })).not.toBeInTheDocument();
    expect(company.queryByRole("button", { name: "Editar escala salarial" })).not.toBeInTheDocument();
    expect(
      company.queryByRole("button", { name: "Guardar escala salarial" }),
    ).not.toBeInTheDocument();
    expect(
      company.getAllByText(/Las acciones de escritura están deshabilitadas/).length,
    ).toBeGreaterThan(0);
    expect((await runAxe(company.container)).violations).toEqual([]);
    company.unmount();

    const administration = renderPage(<AdministrationPage />);
    await administration.findByRole("table", { name: /Usuarios del tenant/ });
    expect(administration.queryByRole("button", { name: "Crear usuario" })).not.toBeInTheDocument();
    expect(
      administration.queryByRole("button", { name: "Guardar cambios" }),
    ).not.toBeInTheDocument();
    expect(
      administration.queryByRole("button", { name: "Desactivar usuario" }),
    ).not.toBeInTheDocument();
    expect(administration.getByText(/Contexto de referencia: solo lectura/)).toBeInTheDocument();
    expect((await runAxe(administration.container)).violations).toEqual([]);
    administration.unmount();

    const catalogs = renderPage(<CatalogsPage />);
    await catalogs.findByRole("table", { name: /Enlaces del tenant/ });
    await user.click(catalogs.getByRole("tab", { name: /Glosario/ }));
    await catalogs.findByRole("table", { name: /Términos y definiciones del tenant/ });
    expect(catalogs.queryByRole("button", { name: "Crear enlace" })).not.toBeInTheDocument();
    expect(catalogs.queryByRole("button", { name: "Agregar término" })).not.toBeInTheDocument();
    expect(catalogs.getByText(/Contexto de referencia: solo lectura/)).toBeInTheDocument();
    expect((await runAxe(catalogs.container)).violations).toEqual([]);
  });

  it("renders no form on the panels whose permission the session lacks", async () => {
    const user = userEvent.setup();
    setSyntheticSessionOverrides({
      permissions: [
        "Companies.Read",
        "Documents.Read",
        "Glossary.Read",
        "Links.Read",
        "SharedCatalog.Read",
        "Users.Read",
      ],
    });

    const { container } = renderPage(<CompanyPage />);
    await screen.findByText("Empresa sintética");

    expect(screen.queryByRole("button", { name: "Guardar nombre" })).not.toBeInTheDocument();
    expect(
      screen.queryByRole("button", { name: "Guardar escala salarial" }),
    ).not.toBeInTheDocument();
    expect(screen.getAllByText(/Su rol no incluye permiso de escritura/).length).toBe(1);
    expect((await runAxe(container)).violations).toEqual([]);
    await user.click(screen.getByRole("tab", { name: /Escalas/ }));
    expect(await screen.findByRole("table", { name: /Escalas salariales configuradas/ })).toBeInTheDocument();
    expect(screen.getAllByText(/Su rol no incluye permiso de escritura/).length).toBe(1);
    expect((await runAxe(container)).violations).toEqual([]);
  });
});
