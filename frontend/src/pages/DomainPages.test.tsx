import { render, screen } from "@testing-library/react";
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

function renderPage(page: React.ReactNode) {
  return render(
    <MemoryRouter>
      <SessionProvider>{page}</SessionProvider>
    </MemoryRouter>,
  );
}

describe("F3 domain pages", () => {
  beforeEach(() => setSyntheticSignedIn(true));

  it("renders the organization tree with a semantic table", async () => {
    const { container } = renderPage(<OrganizationPage />);

    expect(
      await screen.findByText("Administración sintética · Administrativo"),
    ).toBeInTheDocument();
    expect(
      screen.getByRole("table", { name: "Cargos de Administración sintética" }),
    ).toBeInTheDocument();
    expect(screen.getByRole("rowheader", { name: "Analista sintético" })).toBeInTheDocument();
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
    expect(screen.getByRole("button", { name: "Exportar CSV" })).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("renders periods, payroll, benefits and performance", async () => {
    const { container } = renderPage(<OperationsPage />);

    expect(
      await screen.findByRole("table", { name: "Periodos de nómina del tenant" }),
    ).toBeInTheDocument();
    expect(
      screen.getByRole("table", { name: "Entradas de nómina y factor derivado" }),
    ).toBeInTheDocument();
    expect(
      screen.getByRole("table", { name: "Matriz de beneficios con total y diferencia derivados" }),
    ).toBeInTheDocument();
    expect(
      screen.getByRole("table", { name: "Evaluaciones de desempeño del tenant" }),
    ).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Exportar CSV" })).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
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
