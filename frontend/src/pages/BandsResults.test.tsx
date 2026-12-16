import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it } from "vitest";

import {
  fractionToPercentInput,
  percentInputToFraction,
  shiftDecimalPoint,
} from "../components/domain/BandsResultsPanels";
import { BandsPage, ResultsPage } from "./DomainPages";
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
 * F5 write panels for the last two screens that kept a Razor form. Every case runs against
 * synthetic mocks (A-002): the assertions pin that the browser sends configured inputs only — never
 * a band, a difference or a ratio computed on the client.
 */
describe("F5 band and result mutations", () => {
  beforeEach(() => setSyntheticSignedIn(true));

  it("sends the six configured rates as fractions and never a derived band", async () => {
    const user = userEvent.setup();
    let sent: unknown = null;
    let csrf: string | null = null;
    server.use(
      http.post(`${base}/api/v1/salary-bands/:category`, async ({ request }) => {
        csrf = request.headers.get("x-csrf-token");
        sent = await request.json();
        return HttpResponse.json({
          category: "Administrative",
          minimumSalary: 900,
          growthRate: 0.5,
          progressionRate: 0.9,
          annualMinimumSalary: 10800,
          annualGrowthRate: 0.5,
          annualProgressionRate: 0.9,
          population: 2,
          rows: [
            {
              gradeOrdinal: 1,
              monthlyMinimum: 900,
              monthlyMidpoint: 1350,
              monthlyMaximum: 2565,
              annualMinimum: 10800,
              annualMidpoint: 16200,
              annualMaximum: 30780,
            },
          ],
        });
      }),
    );

    const { container } = renderPage(<BandsPage />);
    await screen.findByText(/Categoría administrativa/);
    await user.click(screen.getAllByRole("button", { name: "Editar parámetros" })[0]);

    const minimumInput = screen.getByLabelText(/Salario mínimo mensual/);
    const annualInput = screen.getByLabelText(/Salario mínimo anual/);
    await user.clear(minimumInput);
    await user.type(minimumInput, "900");
    await user.clear(annualInput);
    await user.type(annualInput, "10800");
    await user.click(screen.getByRole("button", { name: "Guardar parámetros" }));

    expect(await screen.findByText("Parámetros de bandas guardados.")).toBeInTheDocument();
    expect(csrf).toBe("synthetic-csrf-token");
    // The form showed 10 % / 5 % (the fixture rates) and now sends the edited amounts with the
    // percentages converted back to their fraction form — no band value travels in the body.
    expect(sent).toEqual({
      minimumSalary: "900",
      growthRate: "0.1",
      progressionRate: "0.05",
      annualMinimumSalary: "10800",
      annualGrowthRate: "0.1",
      annualProgressionRate: "0.05",
    });
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("marks the configured amount as required in the edit drawer", async () => {
    const user = userEvent.setup();
    renderPage(<BandsPage />);
    await screen.findByText(/Categoría administrativa/);
    await user.click(screen.getAllByRole("button", { name: "Editar parámetros" })[0]);

    // Native validation is the first gate; the panel's own field check is the second and only
    // runs when a value passes the browser but is not a decimal.
    expect(screen.getAllByLabelText(/Salario mínimo mensual/)[0]).toBeRequired();
    expect(screen.getAllByLabelText(/Salario mínimo mensual/)[0]).toHaveAttribute("type", "number");
    expect(screen.getAllByLabelText(/Crecimiento entre grados, mensual/)[0]).toBeRequired();
  });

  it("saves sales and budget and renders the server result", async () => {
    const user = userEvent.setup();
    let sent: unknown = null;
    server.use(
      http.post(`${base}/api/v1/results/:periodId/inputs`, async ({ request }) => {
        sent = await request.json();
        return HttpResponse.json({
          periodId: 1,
          periodName: "Nómina sintética 2026",
          sales: 200000,
          budget: 70000,
          totalCost: 12000,
          salesDifference: "188000.00",
          salesRatio: "6.00 %",
          budgetDifference: "58000.00",
          rows: [],
        });
      }),
    );

    renderPage(<ResultsPage />);
    await screen.findByRole("table", { name: /Resultados por cargo/ });
    await user.click(screen.getByRole("button", { name: "Editar ventas y presupuesto" }));

    const salesInput = screen.getByLabelText(/Ventas del periodo/);
    await user.clear(salesInput);
    await user.type(salesInput, "200000");
    const budgetInput = screen.getByLabelText(/Presupuesto de nómina/);
    await user.clear(budgetInput);
    await user.type(budgetInput, "70000");
    await user.click(screen.getByRole("button", { name: "Guardar ventas y presupuesto" }));

    expect(await screen.findByText("Ventas y presupuesto guardados.")).toBeInTheDocument();
    expect(sent).toEqual({ sales: "200000", budget: "70000" });
  });

  it("announces a 409 conflict as an accessible alert", async () => {
    const user = userEvent.setup();
    server.use(
      http.post(`${base}/api/v1/results/:periodId/inputs`, () =>
        HttpResponse.json({ title: "Periodo cerrado", status: 409 }, { status: 409 }),
      ),
    );

    renderPage(<ResultsPage />);
    await screen.findByRole("table", { name: /Resultados por cargo/ });
    await user.click(screen.getByRole("button", { name: "Editar ventas y presupuesto" }));

    await user.click(screen.getByRole("button", { name: "Guardar ventas y presupuesto" }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "La operación entra en conflicto con el estado actual del registro.",
    );
  });

  it("offers no write control on a reference read-only tenant", async () => {
    setSyntheticSessionOverrides({ isReadOnly: true, isReference: true });

    renderPage(<BandsPage />);
    await screen.findByText(/Categoría administrativa/);
    renderPage(<ResultsPage />);
    await screen.findAllByRole("table", { name: /Resultados por cargo/ });

    expect(screen.queryByRole("button", { name: "Guardar parámetros" })).not.toBeInTheDocument();
    expect(
      screen.queryByRole("button", { name: "Guardar ventas y presupuesto" }),
    ).not.toBeInTheDocument();
    expect(
      screen.getAllByText(/Las acciones de escritura están deshabilitadas/).length,
    ).toBeGreaterThan(0);
  });

  it("offers no write control without the module permission", async () => {
    setSyntheticSessionOverrides({ permissions: ["SalaryBands.Read", "Results.Read"] });

    renderPage(<BandsPage />);
    await screen.findByText(/Categoría administrativa/);

    expect(screen.queryByRole("button", { name: "Guardar parámetros" })).not.toBeInTheDocument();
    expect(screen.getAllByText(/Su rol no incluye permiso de escritura/).length).toBeGreaterThan(0);
  });
});

/**
 * The percentage is a display unit. These cases pin that the conversion is a digit shift, so no
 * binary floating point ever touches a configured rate (`0.9 * 100` is not 90 in IEEE-754).
 */
describe("rate unit conversion", () => {
  it("shifts the decimal point without floating point artefacts", () => {
    expect(shiftDecimalPoint("0.9", 2)).toBe("90");
    expect(shiftDecimalPoint("0.5", 2)).toBe("50");
    expect(shiftDecimalPoint("0.05", 2)).toBe("5");
    expect(shiftDecimalPoint("0.125", 2)).toBe("12.5");
    expect(shiftDecimalPoint("50", -2)).toBe("0.5");
    expect(shiftDecimalPoint("90", -2)).toBe("0.9");
    expect(shiftDecimalPoint("5", -2)).toBe("0.05");
    expect(shiftDecimalPoint("abc", 2)).toBe("");
  });

  it("round-trips a fraction through the percentage label", () => {
    expect(fractionToPercentInput(0.9)).toBe("90");
    expect(percentInputToFraction("90")).toBe("0.9");
    expect(percentInputToFraction("0,9")).toBe("0.009");
    expect(percentInputToFraction("")).toBeNull();
    expect(percentInputToFraction("1,2,3")).toBeNull();
  });
});
