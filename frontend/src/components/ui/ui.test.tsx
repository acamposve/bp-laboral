import { render } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";

import { runAxe } from "../../test/axe";
import { AlertBanner } from "./AlertBanner";
import { EmptyState } from "./EmptyState";
import { FormGrid, FormItem } from "./FormGrid";
import { KpiRow } from "./KpiRow";
import { PageHeader } from "./PageHeader";
import { SectionCard } from "./SectionCard";
import { StatusBadge } from "./StatusBadge";

describe("PageHeader", () => {
  it("renders the h1 heading target with description and actions", () => {
    const { getByRole, getByText } = render(
      <PageHeader
        title="Operaciones"
        description="Estado de los módulos operativos."
        actions={<button type="button">Exportar</button>}
      />,
    );
    const heading = getByRole("heading", { level: 1, name: "Operaciones" });
    expect(heading).toHaveAttribute("tabindex", "-1");
    expect(getByText("Operaciones")).toBeTruthy();
    expect(getByRole("button", { name: "Exportar" })).toBeTruthy();
  });

  it("keeps axe clean", async () => {
    const { container } = render(
      <PageHeader title="Panel" description="Resumen general" actions={<button>Acción</button>} />,
    );
    const results = await runAxe(container);
    expect(results.violations).toEqual([]);
  });
});

describe("SectionCard", () => {
  it("renders a labelled section with title, description and actions", () => {
    const { getByRole, getByText } = render(
      <SectionCard
        title="Alta y cierre de periodos"
        description="Los solapamientos los rechaza el servidor."
        actions={<button type="button">Nuevo</button>}
      >
        <p>Contenido</p>
      </SectionCard>,
    );
    expect(getByRole("region", { name: "Alta y cierre de periodos" })).toBeTruthy();
    expect(getByRole("heading", { name: "Alta y cierre de periodos" })).toBeTruthy();
    expect(getByText("Contenido")).toBeTruthy();
    expect(getByRole("button", { name: "Nuevo" })).toBeTruthy();
  });

  it("keeps axe clean", async () => {
    const { container } = render(
      <SectionCard title="Sección">
        <p>Contenido</p>
      </SectionCard>,
    );
    const results = await runAxe(container);
    expect(results.violations).toEqual([]);
  });
});

describe("FormGrid", () => {
  it("lays fields out in a grid", () => {
    const { getByLabelText, getByText } = render(
      <FormGrid columns={2}>
        <FormItem>
          <input aria-label="Campo A" />
        </FormItem>
        <FormItem>
          <span>Contenido B</span>
        </FormItem>
      </FormGrid>,
    );
    expect(getByLabelText("Campo A")).toBeTruthy();
    expect(getByText("Contenido B")).toBeTruthy();
  });
});

describe("AlertBanner", () => {
  it("announces errors with role=alert and the rest with role=status", () => {
    const { getByRole, rerender } = render(<AlertBanner tone="error">Falló</AlertBanner>);
    expect(getByRole("alert").textContent).toContain("Falló");
    rerender(<AlertBanner tone="success">Guardado</AlertBanner>);
    expect(getByRole("status").textContent).toContain("Guardado");
  });
});

describe("StatusBadge", () => {
  it("renders the label as a chip", () => {
    const { getByText } = render(<StatusBadge tone="success" label="Abierto" />);
    expect(getByText("Abierto")).toBeTruthy();
  });
});

describe("KpiRow", () => {
  it("renders one card per KPI with label and value", () => {
    const { getByText } = render(
      <KpiRow
        items={[
          { label: "Periodos abiertos", value: 2, detail: "1 de nómina" },
          { label: "Beneficios", value: 0, tone: "warning" },
        ]}
      />,
    );
    expect(getByText("Periodos abiertos")).toBeTruthy();
    expect(getByText("2")).toBeTruthy();
    expect(getByText("1 de nómina")).toBeTruthy();
    expect(getByText("Beneficios")).toBeTruthy();
  });

  it("keeps axe clean", async () => {
    const { container } = render(<KpiRow items={[{ label: "KPI", value: 1 }]} />);
    const results = await runAxe(container);
    expect(results.violations).toEqual([]);
  });
});

describe("EmptyState", () => {
  it("renders title, hint and an optional CTA", async () => {
    const onClick = vi.fn();
    const { getByRole, getByText, queryByRole, rerender } = render(
      <EmptyState
        title="Sin datos todavía"
        hint="Cree un periodo para comenzar."
        action={{ label: "Crear el primer periodo", onClick }}
      />,
    );
    expect(getByText("Sin datos todavía")).toBeTruthy();
    await userEvent.click(getByRole("button", { name: "Crear el primer periodo" }));
    expect(onClick).toHaveBeenCalledOnce();

    rerender(<EmptyState title="Sin datos todavía" />);
    expect(getByRole("status").textContent).toContain("Sin datos todavía");
    expect(queryByRole("button")).toBeNull();
  });
});
