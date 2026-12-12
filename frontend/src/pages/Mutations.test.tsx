import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it } from "vitest";

import { OperationsPage, OrganizationPage, ValuationPage } from "./DomainPages";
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
 * F4 authorized mutations. Every assertion runs against synthetic fixtures and synthetic API
 * mocks (A-002); no real tenant, credential or personal data is involved.
 */
describe("F4 authorized mutations", () => {
  beforeEach(() => setSyntheticSignedIn(true));

  it("creates a department through labeled fields and announces success", async () => {
    const user = userEvent.setup();
    let csrf: string | null = null;
    let body: unknown = null;
    server.use(
      http.post(`${base}/api/v1/departments`, async ({ request }) => {
        csrf = request.headers.get("x-csrf-token");
        body = await request.json();
        return HttpResponse.json({
          id: 2,
          name: "Nómina sintética",
          category: "Workshop",
          isActive: true,
        });
      }),
    );

    const { container } = renderPage(<OrganizationPage />);
    await screen.findByText("Administración sintética · Administrativo");

    await user.type(screen.getByLabelText(/Nombre del departamento/), "Nómina sintética");
    await user.selectOptions(screen.getByLabelText(/Categoría/), "2");
    await user.click(screen.getByRole("button", { name: "Crear departamento" }));

    expect(await screen.findByText("Departamento creado.")).toBeInTheDocument();
    expect(csrf).toBe("synthetic-csrf-token");
    expect(body).toEqual({ name: "Nómina sintética", category: 2 });
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("validates the required name on the client and keeps the request unsent", async () => {
    const user = userEvent.setup();
    let called = false;
    server.use(
      http.post(`${base}/api/v1/departments`, () => {
        called = true;
        return HttpResponse.json({ id: 2, name: "x", category: "Administrative", isActive: true });
      }),
    );

    renderPage(<OrganizationPage />);
    await screen.findByText("Administración sintética · Administrativo");

    await user.click(screen.getByRole("button", { name: "Crear departamento" }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "El nombre del departamento es obligatorio.",
    );
    expect(screen.getByLabelText(/Nombre del departamento/)).toHaveAttribute(
      "aria-invalid",
      "true",
    );
    expect(called).toBe(false);
  });

  it("announces an API conflict as an accessible alert", async () => {
    const user = userEvent.setup();
    server.use(
      http.post(`${base}/api/v1/departments`, () =>
        HttpResponse.json(
          { title: "Nombre duplicado", status: 409, detail: "Conflicto." },
          { status: 409 },
        ),
      ),
    );

    renderPage(<OrganizationPage />);
    await screen.findByText("Administración sintética · Administrativo");

    await user.type(screen.getByLabelText(/Nombre del departamento/), "Duplicado sintético");
    await user.click(screen.getByRole("button", { name: "Crear departamento" }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "La operación entra en conflicto con el estado actual del registro.",
    );
  });

  it("blocks every write control on a reference read-only tenant", async () => {
    setSyntheticSessionOverrides({ isReadOnly: true, isReference: true });

    renderPage(<OrganizationPage />);
    await screen.findByText("Administración sintética · Administrativo");

    expect(
      screen.getAllByText(/Las acciones de escritura están deshabilitadas/).length,
    ).toBeGreaterThan(0);
    expect(screen.queryByRole("button", { name: "Crear departamento" })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Crear cargo" })).not.toBeInTheDocument();
    expect(screen.queryByLabelText(/Nombre del departamento/)).not.toBeInTheDocument();
  });

  it("blocks writes when the role lacks the module permission", async () => {
    setSyntheticSessionOverrides({
      permissions: ["Departments.Read", "Jobs.Read", "Valuation.Read"],
    });

    renderPage(<OrganizationPage />);
    await screen.findByText("Administración sintética · Administrativo");

    expect(screen.getAllByText(/Su rol no incluye permiso de escritura/).length).toBeGreaterThan(0);
    expect(screen.queryByRole("button", { name: "Crear departamento" })).not.toBeInTheDocument();
  });

  it("recalculates the grade of a stale valuation", async () => {
    const user = userEvent.setup();
    server.use(
      http.get(`${base}/api/v1/valuations`, () =>
        HttpResponse.json([
          {
            jobRoleId: 11,
            valuationId: 201,
            jobName: "Operario sintético",
            departmentName: "Taller sintético",
            category: "Workshop",
            score: 400,
            grade: "G3",
            hasValuation: true,
            provenance: "Detailed",
            gradeStatus: "Stale",
            isStale: true,
            evaluatedAtUtc: "2026-12-11T00:00:00Z",
          },
        ]),
      ),
    );

    const { container } = renderPage(<ValuationPage />);
    await screen.findByText("Grado obsoleto");

    await user.selectOptions(screen.getByLabelText(/Valoración obsoleta/), "201");
    await user.click(screen.getByRole("button", { name: "Recalcular grado" }));

    expect(
      await screen.findByText("Grado recalculado contra la escala vigente."),
    ).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("creates a payroll entry without ever sending a client-side factor", async () => {
    const user = userEvent.setup();
    let body: Record<string, unknown> | null = null;
    server.use(
      http.post(`${base}/api/v1/payroll`, async ({ request }) => {
        body = (await request.json()) as Record<string, unknown>;
        return HttpResponse.json({
          id: 2,
          periodId: 1,
          periodName: "Nómina sintética 2026",
          jobName: "Analista sintético",
          departmentName: "Administración sintética",
          monthlySalary: 1200,
          annualPackage: 14400,
          foreignCurrencyMonthly: 0,
          factor: 12,
          factorOutOfRange: false,
          tenureYears: 3,
        });
      }),
    );

    renderPage(<OperationsPage />);
    await screen.findByRole("table", { name: "Entradas de nómina y factor derivado" });

    await user.selectOptions(screen.getByLabelText(/^Periodo de nómina/), "1");
    await user.selectOptions(screen.getByLabelText(/^Cargo/), "10");
    await user.type(screen.getByLabelText(/Salario mensual/), "1200");
    await user.type(screen.getByLabelText(/Paquete anual/), "14400");
    await user.click(screen.getByRole("button", { name: "Crear entrada de nómina" }));

    expect(
      await screen.findByText(
        "Entrada de nómina creada; el factor lo derivó el servidor (NOM-1/NOM-2).",
      ),
    ).toBeInTheDocument();
    expect(body).not.toBeNull();
    expect(body).not.toHaveProperty("factor");
    expect(body).toMatchObject({
      periodId: 1,
      jobRoleId: 10,
      monthlySalary: "1200",
      annualPackage: "14400",
    });
  });

  it("derives benefit totals on the server and never sends them", async () => {
    const user = userEvent.setup();
    let body: Record<string, unknown> | null = null;
    server.use(
      http.post(`${base}/api/v1/benefits`, async ({ request }) => {
        body = (await request.json()) as Record<string, unknown>;
        return HttpResponse.json({
          id: 2,
          periodId: 2,
          periodName: "Beneficios sintéticos",
          name: "Beneficio sintético",
          amount: 100,
          headcount: 2,
          frequency: "Monthly",
          kind: "Fixed",
          budget: 3000,
          total: 2400,
          difference: 600,
        });
      }),
    );

    renderPage(<OperationsPage />);
    await screen.findByRole("table", {
      name: "Matriz de beneficios con total y diferencia derivados",
    });

    await user.selectOptions(screen.getByLabelText(/^Periodo$/), "2");
    await user.type(screen.getByLabelText(/Nombre del beneficio/), "Beneficio sintético");
    await user.type(screen.getByLabelText(/Monto por persona/), "100");
    await user.type(screen.getByLabelText(/^Personas/), "2");
    await user.type(screen.getByLabelText(/^Presupuesto/), "3000");
    await user.click(screen.getByRole("button", { name: "Crear beneficio" }));

    expect(
      await screen.findByText(
        "Beneficio creado; total y diferencia se derivaron en el servidor (BEN-1).",
      ),
    ).toBeInTheDocument();
    expect(body).not.toHaveProperty("total");
    expect(body).not.toHaveProperty("difference");
  });

  it("finalizes an evaluation and announces that the server locked it", async () => {
    const user = userEvent.setup();
    renderPage(<OperationsPage />);
    await screen.findByRole("table", { name: "Evaluaciones de desempeño del tenant" });

    await user.selectOptions(screen.getByLabelText(/^Evaluación$/), "1");
    await screen.findByRole("table", { name: "Tareas del objetivo Objetivo sintético" });
    await user.click(screen.getByRole("button", { name: "Finalizar evaluación" }));

    expect(
      await screen.findByText(
        "Evaluación finalizada y bloqueada; el servidor recalculó los puntajes (DES-1/DES-2).",
      ),
    ).toBeInTheDocument();
  });
});
