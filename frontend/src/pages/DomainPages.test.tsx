import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it } from "vitest";

import {
  BandsPage,
  OperationsPage,
  OrganizationPage,
  ResultsPage,
  ValuationPage,
} from "./DomainPages";
import { SessionProvider } from "../session/SessionContext";
import { runAxe } from "../test/axe";
import { server } from "../test/mocks/server";
import { setSyntheticSignedIn } from "../test/mocks/handlers";

function renderPage(page: React.ReactNode, initialEntries?: string[]) {
  return render(
    <MemoryRouter initialEntries={initialEntries}>
      <SessionProvider>{page}</SessionProvider>
    </MemoryRouter>,
  );
}

describe("F3 domain pages", () => {
  beforeEach(() => setSyntheticSignedIn(true));

  it("renders the organization tree with a semantic table", async () => {
    const { container } = renderPage(<OrganizationPage />);

    expect(await screen.findByRole("table", { name: /Departamentos del tenant/ })).toBeInTheDocument();
    expect(screen.getByRole("tab", { name: /Cargos/ })).toBeInTheDocument();
    expect(screen.getByRole("tab", { name: /Descripciones/ })).toBeInTheDocument();
    expect(screen.getByRole("table", { name: /Departamentos del tenant/ })).toBeInTheDocument();
    expect(screen.getByRole("table", { name: /Cargos con línea de reporte/ })).toBeInTheDocument();
    expect(screen.getByRole("rowheader", { name: "Analista sintético" })).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("switches structure to descriptions and opens the row editor in a drawer", async () => {
    const user = userEvent.setup();
    const { container } = renderPage(<OrganizationPage />);

    await screen.findByRole("table", { name: /Cargos con línea de reporte/ });
    await user.click(screen.getByRole("tab", { name: /Descripciones/ }));
    expect(await screen.findByRole("table", { name: /Seleccione un cargo para editar/ })).toBeInTheDocument();
    await user.click(screen.getByRole("button", { name: "Editar descripción" }));

    expect(await screen.findByRole("dialog", { name: "Descripción de cargo" })).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("renders valuation provenance and an accessible score graphic", async () => {
    const { container } = renderPage(<ValuationPage />);

    expect(await screen.findByText("Detailed")).toBeInTheDocument();
    expect(screen.getByRole("img", { name: "Puntaje 500 de 1000" })).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("renders salary bands for both categories", async () => {
    const { container } = renderPage(<BandsPage />);

    expect(await screen.findByText(/Categoría administrativa/)).toBeInTheDocument();
    expect(screen.getByText(/Categoría taller/)).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("renders compensation results with server values", async () => {
    const { container } = renderPage(<ResultsPage />);

    expect(await screen.findByRole("table", { name: /Resultados por cargo/ })).toBeInTheDocument();
    expect(screen.getByText("1.10")).toBeInTheDocument();
    expect(
      screen.getByRole("table", { name: /Catálogo aprobado de indicadores/ }),
    ).toBeInTheDocument();
    expect(screen.getByRole("rowheader", { name: "Dotación" })).toBeInTheDocument();
    expect(
      screen.getByRole("table", { name: /Distribución de cargos por cuartil/ }),
    ).toBeInTheDocument();
    expect(screen.getByRole("rowheader", { name: "Cuartil 4" })).toBeInTheDocument();
    expect(screen.getByRole("img", { name: "Cuartil 1: 1 de 4 cargos" })).toBeInTheDocument();
    expect(screen.getByText("100.00 %")).toBeInTheDocument();
    expect(screen.queryByText(/percentil/i)).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Exportar CSV" })).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("renders explicit empty quartile buckets without inventing a distribution", async () => {
    server.use(
      http.get("*/api/v1/quartiles/:periodId", () =>
        HttpResponse.json({
          periodId: 1,
          periodName: "Nómina sintética 2026",
          currency: "VEF",
          asOfDate: "2026-12-31",
          departmentId: null,
          departmentName: null,
          maxAnnualPackage: null,
          jobCount: 0,
          classifiedCount: 0,
          nullReason: "no_jobs",
          disclaimer: "Los cuartiles son fracciones del paquete anual máximo del alcance consultado.",
          notes: [],
          buckets: [
            {
              code: "quartile_1",
              label: "Cuartil 1",
              rangeLabel: "0 % a menos de 25 % del máximo",
              ordinal: 1,
              count: 0,
              percentageOfJobs: null,
            },
            {
              code: "quartile_2",
              label: "Cuartil 2",
              rangeLabel: "25 % a menos de 50 % del máximo",
              ordinal: 2,
              count: 0,
              percentageOfJobs: null,
            },
            {
              code: "quartile_3",
              label: "Cuartil 3",
              rangeLabel: "50 % a menos de 75 % del máximo",
              ordinal: 3,
              count: 0,
              percentageOfJobs: null,
            },
            {
              code: "quartile_4",
              label: "Cuartil 4",
              rangeLabel: "75 % a 100 % del máximo (incluye el máximo)",
              ordinal: 4,
              count: 0,
              percentageOfJobs: null,
            },
          ],
          jobs: [],
        }),
      ),
    );

    const { container } = renderPage(<ResultsPage />);

    expect(await screen.findByText(/no tiene filas de nómina para el alcance/)).toBeInTheDocument();
    expect(
      screen.getByRole("table", { name: /Distribución de cargos por cuartil/ }),
    ).toBeInTheDocument();
    expect(screen.queryByRole("table", { name: /Cargos y su cuartil/ })).not.toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("renders periods, payroll, benefits and performance", async () => {
    const { container } = renderPage(<OperationsPage />, ["/operaciones?tab=nomina"]);

    expect(
      await screen.findByRole("table", { name: "Periodos de nómina del tenant" }),
    ).toBeInTheDocument();
    expect(
      screen.getByRole("table", { name: "Entradas de nómina y factor derivado" }),
    ).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
    expect(screen.getByRole("button", { name: "Exportar CSV" })).toBeInTheDocument();

    // The other submodules live behind URL-synced tabs.
    await userEvent.click(screen.getByRole("tab", { name: /Beneficios/ }));
    expect(
      await screen.findByRole("table", { name: "Matriz de beneficios con total y diferencia derivados" }),
    ).toBeInTheDocument();
    await userEvent.click(screen.getByRole("tab", { name: /Desempeño/ }));
    expect(
      await screen.findByRole("table", { name: "Evaluaciones de desempeño del tenant" }),
    ).toBeInTheDocument();
  });

  it("announces a 403 domain error", async () => {
    server.use(
      http.get("http://localhost:3000/api/v1/organization", () =>
        HttpResponse.json({ title: "Prohibido", status: 403 }, { status: 403 }),
      ),
    );
    renderPage(<OrganizationPage />);

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "No tiene permisos para esta sección.",
    );
  });
});
