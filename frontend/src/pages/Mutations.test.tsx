import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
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
    await screen.findByRole("table", { name: /Departamentos del tenant/ });

    await user.click(screen.getByRole("button", { name: "+ Nuevo departamento" }));
    await screen.findByRole("dialog", { name: "Nuevo departamento" });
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
    await screen.findByRole("table", { name: /Departamentos del tenant/ });

    await user.click(screen.getByRole("button", { name: "+ Nuevo departamento" }));
    await screen.findByRole("dialog", { name: "Nuevo departamento" });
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
    await screen.findByRole("table", { name: /Departamentos del tenant/ });

    await user.click(screen.getByRole("button", { name: "+ Nuevo departamento" }));
    await screen.findByRole("dialog", { name: "Nuevo departamento" });
    await user.type(screen.getByLabelText(/Nombre del departamento/), "Duplicado sintético");
    await user.click(screen.getByRole("button", { name: "Crear departamento" }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "La operación entra en conflicto con el estado actual del registro.",
    );
  });

  it("blocks every write control on a reference read-only tenant", async () => {
    setSyntheticSessionOverrides({ isReadOnly: true, isReference: true });

    renderPage(<OrganizationPage />);
    await screen.findByRole("table", { name: /Departamentos del tenant/ });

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
    await screen.findByRole("table", { name: /Departamentos del tenant/ });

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

    await user.click(screen.getByRole("button", { name: "Recalcular grado" }));
    const drawer = await screen.findByRole("dialog", { name: /Recalcular grado · Operario sintético/ });
    await user.click(within(drawer).getByRole("button", { name: "Recalcular grado" }));

    expect(
      await screen.findByText("Grado recalculado contra la escala vigente."),
    ).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("opens the direct valuation form from its row action", async () => {
    const user = userEvent.setup();
    let sent: unknown = null;
    server.use(
      http.post(`${base}/api/v1/valuations/:jobRoleId/direct`, async ({ request }) => {
        sent = await request.json();
        return HttpResponse.json({
          valuationId: 202,
          jobRoleId: 10,
          score: 650,
          grade: "G6",
          provenance: "Direct",
          gradeStatus: "Derived",
          isStale: false,
        });
      }),
    );

    renderPage(<ValuationPage />);
    await screen.findByRole("table", { name: /Valoración más reciente por cargo/ });
    await user.click(screen.getByRole("button", { name: "Valorar" }));
    await screen.findByRole("dialog", { name: /Valorar cargo · Analista sintético/ });
    await user.clear(screen.getByLabelText(/Puntaje directo/));
    await user.type(screen.getByLabelText(/Puntaje directo/), "650");
    await user.click(screen.getByRole("button", { name: "Guardar valoración" }));

    expect(await screen.findByText(/Valoración directa guardada/)).toBeInTheDocument();
    expect(sent).toEqual({ score: 650, acreditacion: false });
  });

  it("opens job edit from its table row in a drawer", async () => {
    const user = userEvent.setup();
    let sent: unknown = null;
    server.use(
      http.patch(`${base}/api/v1/jobs/:jobId`, async ({ request }) => {
        sent = await request.json();
        return HttpResponse.json({
          id: 10,
          name: "Analista actualizado",
          score: 500,
          grade: "G5",
          isActive: true,
        });
      }),
    );

    renderPage(<OrganizationPage />);
    await screen.findByRole("table", { name: /Cargos con línea de reporte/ });
    await user.click(screen.getByRole("button", { name: "Editar" }));
    await screen.findByRole("dialog", { name: /Editar cargo · Analista sintético/ });
    const name = screen.getByLabelText("Nombre del cargo");
    await user.clear(name);
    await user.type(name, "Analista actualizado");
    await user.click(screen.getByRole("button", { name: "Guardar" }));

    expect(await screen.findByText("Cargo actualizado.")).toBeInTheDocument();
    expect(sent).toEqual({ name: "Analista actualizado", score: 500 });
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
          baseSalary: 1000,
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

    // The create form lives in a drawer opened by the primary action.
    await user.click(screen.getByRole("button", { name: "+ Nueva entrada" }));
    await screen.findByRole("dialog", { name: "Nueva entrada de nómina" });

    await user.selectOptions(screen.getByLabelText(/^Periodo de nómina/), "1");
    await user.selectOptions(screen.getByLabelText(/^Cargo/), "10");
    await user.type(screen.getByLabelText(/Sueldo base mensual/), "1000");
    await user.type(screen.getByLabelText(/Salario mensual/), "1200");
    await user.type(screen.getByLabelText(/Paquete anual/), "14400");
    await user.click(screen.getByRole("button", { name: "Guardar" }));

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
      baseSalary: "1000",
      monthlySalary: "1200",
      annualPackage: "14400",
    });
  });

  it("deactivates a payroll entry logically and keeps the row", async () => {
    const user = userEvent.setup();
    let hit = "";
    server.use(
      http.post(`${base}/api/v1/payroll/:entryId/deactivate`, ({ request, params }) => {
        const csrf = request.headers.get("x-csrf-token");
        if (csrf !== "synthetic-csrf-token") {
          return HttpResponse.json({ title: "CSRF" }, { status: 400 });
        }
        hit = String(params.entryId);
        return HttpResponse.json({
          id: 1,
          periodId: 1,
          periodName: "Nómina sintética 2026",
          jobName: "Analista sintético",
          departmentName: "Administración sintética",
          baseSalary: 900,
          monthlySalary: 1000,
          annualPackage: 12000,
          foreignCurrencyMonthly: 0,
          factor: 1,
          factorOutOfRange: false,
          tenureYears: 3,
          isActive: false,
        });
      }),
    );

    renderPage(<OperationsPage />);
    await screen.findByRole("table", { name: "Entradas de nómina y factor derivado" });

    // Row action opens the edit drawer, which carries the deactivate action.
    await user.click(screen.getAllByRole("button", { name: "Editar" })[0]);
    await screen.findByRole("dialog", { name: /Editar entrada/ });
    await user.click(screen.getByRole("button", { name: "Desactivar entrada" }));

    expect(
      await screen.findByText(
        "Entrada desactivada; se conserva para conciliación y puede reactivarse.",
      ),
    ).toBeInTheDocument();
    expect(hit).toBe("1");
  });

  it("edits a task with the legacy fields and its dated reviews", async () => {
    const user = userEvent.setup();
    let body: Record<string, unknown> | null = null;
    server.use(
      http.put(`${base}/api/v1/performance/:evaluationId/tasks/:taskId`, async ({ request }) => {
        body = (await request.json()) as Record<string, unknown>;
        return HttpResponse.json({
          id: 1,
          periodId: 3,
          periodName: "Evaluación sintética 2026",
          payrollEntryId: 1,
          status: "Draft",
          objectiveScore: null,
          competencyScore: null,
          salaryBaseSnapshot: 1000,
          categoryLabel: "Administrativo",
          finalizedAtUtc: null,
          objectives: [
            {
              id: 20,
              name: "Objetivo sintético",
              weight: 200,
              tasks: [
                {
                  id: 30,
                  objectiveId: 20,
                  description: "Tarea sintética",
                  quality: null,
                  startDate: null,
                  dueDate: null,
                  achievedPercent: 60,
                  evaluatedOpinion: null,
                  supervisorOpinion: null,
                  improvementPlan: null,
                  revisions: [
                    { id: 1, sequence: 1, reviewDate: "2026-01-10", comment: "Revisión 1" },
                  ],
                },
              ],
            },
          ],
          competencies: [{ id: 40, name: "Competencia sintética", weight: 200, rango: null }],
        });
      }),
    );

    const { container } = renderPage(<OperationsPage />);
    await screen.findByRole("table", { name: "Periodos de nómina del tenant" });

    // The task editor lives inside the rate drawer, opened from the performance tab.
    await user.click(screen.getByRole("tab", { name: /Desempeño/ }));
    await screen.findByRole("table", { name: "Evaluaciones de desempeño del tenant" });
    await user.click(screen.getAllByRole("button", { name: "Valorar" })[0]);
    await screen.findByRole("dialog", { name: /Valorar evaluación/ });
    await screen.findByLabelText(/Tarea a editar/);
    await user.selectOptions(screen.getByLabelText(/Tarea a editar/), "30");
    await user.clear(screen.getByLabelText(/Porcentaje logrado/));
    await user.type(screen.getByLabelText(/Porcentaje logrado/), "60");
    fireEvent.change(screen.getByLabelText(/Fecha de la revisión 1/), {
      target: { value: "2026-01-10" },
    });
    await user.type(screen.getByLabelText(/Comentario de la revisión 1/), "Revisión 1");
    await user.click(screen.getByRole("button", { name: "Guardar tarea" }));

    expect(await screen.findByText("Tarea actualizada con sus revisiones.")).toBeInTheDocument();
    expect(body).toMatchObject({
      description: "Tarea sintética",
      achievedPercent: 60,
    });
    const revisions = (body! as { revisions: unknown[] }).revisions;
    expect(revisions).toHaveLength(3);
    expect(revisions).toContainEqual({
      sequence: 1,
      reviewDate: "2026-01-10",
      comment: "Revisión 1",
    });
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("creates an organizational level for the benefit matrix", async () => {
    const user = userEvent.setup();
    let body: Record<string, unknown> | null = null;
    server.use(
      http.post(`${base}/api/v1/benefit-levels`, async ({ request }) => {
        body = (await request.json()) as Record<string, unknown>;
        return HttpResponse.json({ id: 3, name: "Nivel sintético", order: 3, isActive: true });
      }),
    );

    const { container } = renderPage(<OperationsPage />);
    await screen.findByRole("table", { name: "Periodos de nómina del tenant" });

    // The level form lives in a drawer opened from the benefits tab.
    await user.click(screen.getByRole("tab", { name: /Beneficios/ }));
    await screen.findByRole("table", { name: "Niveles organizativos del tenant" });
    await user.click(screen.getByRole("button", { name: "+ Nuevo nivel" }));
    await screen.findByRole("dialog", { name: "Nuevo nivel organizativo" });

    await user.type(screen.getByLabelText(/Nombre del nivel/), "Nivel sintético");
    await user.clear(screen.getByLabelText(/Orden del nivel/));
    await user.type(screen.getByLabelText(/Orden del nivel/), "3");
    await user.click(screen.getByRole("button", { name: "Guardar" }));

    expect(await screen.findByText("Nivel creado.")).toBeInTheDocument();
    expect(body).toMatchObject({ name: "Nivel sintético", order: 3 });
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("assigns active levels to a benefit", async () => {
    const user = userEvent.setup();
    let body: Record<string, unknown> | null = null;
    server.use(
      http.put(`${base}/api/v1/benefits/:benefitId/levels`, async ({ request }) => {
        body = (await request.json()) as Record<string, unknown>;
        return HttpResponse.json({
          id: 1,
          periodId: 2,
          periodName: "Beneficios sintéticos",
          name: "Seguro sintético",
          amount: 100,
          headcount: 2,
          frequency: "Monthly",
          kind: "Fixed",
          budget: 3000,
          total: 2400,
          difference: 600,
          levels: [{ id: 1, name: "Operativo", order: 1, isActive: true }],
        });
      }),
    );

    const { container } = renderPage(<OperationsPage />);
    await screen.findByRole("table", { name: "Periodos de nómina del tenant" });

    // The assignment drawer opens from the benefit's row action on the benefits tab.
    await user.click(screen.getByRole("tab", { name: /Beneficios/ }));
    await screen.findByRole("table", {
      name: "Matriz de beneficios con total y diferencia derivados",
    });
    await user.click(screen.getAllByRole("button", { name: "Niveles" })[0]);
    await screen.findByRole("dialog", { name: /Niveles de:/ });
    await user.click(screen.getByLabelText("Operativo"));
    await user.click(screen.getByRole("button", { name: "Guardar niveles" }));

    // The drawer closes on success; the PUT body is the observable outcome.
    await waitFor(() => expect(body).toEqual({ levelIds: [1] }));
    expect((await runAxe(container)).violations).toEqual([]);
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
    await screen.findByRole("table", { name: "Periodos de nómina del tenant" });

    // The benefit form lives in a drawer opened from the benefits tab.
    await user.click(screen.getByRole("tab", { name: /Beneficios/ }));
    await screen.findByRole("table", {
      name: "Matriz de beneficios con total y diferencia derivados",
    });
    await user.click(screen.getByRole("button", { name: "+ Nuevo beneficio" }));
    await screen.findByRole("dialog", { name: "Nuevo beneficio" });

    await user.selectOptions(screen.getByLabelText(/^Periodo$/), "2");
    await user.type(screen.getByLabelText(/Nombre del beneficio/), "Beneficio sintético");
    await user.type(screen.getByLabelText(/Monto por persona/), "100");
    await user.type(screen.getByLabelText(/^Personas/), "2");
    await user.type(screen.getByLabelText(/^Presupuesto/), "3000");
    await user.click(screen.getByRole("button", { name: "Guardar" }));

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
    await screen.findByRole("table", { name: "Periodos de nómina del tenant" });

    // The rate drawer opens from the evaluation's row action on the performance tab.
    await user.click(screen.getByRole("tab", { name: /Desempeño/ }));
    await screen.findByRole("table", { name: "Evaluaciones de desempeño del tenant" });
    await user.click(screen.getAllByRole("button", { name: "Valorar" })[0]);
    await screen.findByRole("dialog", { name: /Valorar evaluación/ });
    await screen.findByRole("table", { name: "Tareas del objetivo Objetivo sintético" });
    await user.click(screen.getByRole("button", { name: "Finalizar evaluación" }));

    expect(
      await screen.findByText(
        "Evaluación finalizada y bloqueada; el servidor recalculó los puntajes (DES-1/DES-2).",
      ),
    ).toBeInTheDocument();
  });
});
