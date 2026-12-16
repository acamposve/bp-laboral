import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { describe, expect, it, vi } from "vitest";

import { runAxe } from "../../test/axe";
import { FormDrawer } from "./FormDrawer";
import { SubmoduleTabPanel, SubmoduleTabs } from "./SubmoduleTabs";

function renderTabs(initialTab = "nomina") {
  const onChange = vi.fn();
  const view = render(
    <MemoryRouter
      initialEntries={[`/operaciones?tab=${initialTab ?? initialTab}`]}
    >
      <main>
        <SubmoduleTabs
          id="operaciones-tabs"
          tabs={[
            { id: "nomina", label: "Nómina" },
            { id: "beneficios", label: "Beneficios" },
            { id: "desempeno", label: "Desempeño" },
          ]}
          value={initialTab}
          onChange={onChange}
        />
        <SubmoduleTabPanel tabsId="operaciones-tabs" tabId="nomina" activeTabId={initialTab}>
          <p>Panel de nómina</p>
        </SubmoduleTabPanel>
        <SubmoduleTabPanel tabsId="operaciones-tabs" tabId="beneficios" activeTabId={initialTab}>
          <p>Panel de beneficios</p>
        </SubmoduleTabPanel>
      </main>
    </MemoryRouter>,
  );
  return { container: view.container, onChange };
}

describe("SubmoduleTabs", () => {
  it("renders tabs with tablist semantics and no axe violations", async () => {
    document.title = "Prueba";
    document.documentElement.lang = "es";
    const { container } = renderTabs("nomina");
    expect(screen.getByRole("tablist", { name: "Submódulos de la página" })).toBeInTheDocument();
    expect(screen.getByRole("tab", { name: "Nómina" })).toHaveAttribute("aria-selected", "true");
    expect(screen.getByRole("tabpanel", { name: /nómina/i })).toHaveTextContent("Panel de nómina");
    const results = await runAxe(container);
    expect(results.violations).toEqual([]);
  });

  it("updates the tab search param when a tab is clicked", async () => {
    const user = userEvent.setup();
    const { onChange } = renderTabs("nomina");
    await user.click(screen.getByRole("tab", { name: "Beneficios" }));
    expect(onChange).toHaveBeenCalledWith("beneficios");
  });

  it("shows a badge count in the tab label when provided", () => {
    render(
      <MemoryRouter initialEntries={["/operaciones?tab=nomina"]}>
        <SubmoduleTabs
          id="operaciones-tabs"
          tabs={[{ id: "nomina", label: "Nómina", badge: 3 }]}
          value="nomina"
          onChange={() => {}}
        />
      </MemoryRouter>,
    );
    expect(screen.getByRole("tab", { name: "Nómina (3)" })).toBeInTheDocument();
  });
});

describe("FormDrawer", () => {
  function DrawerHarness({ open, onClose }: { open: boolean; onClose: () => void }) {
    return (
      <FormDrawer
        open={open}
        title="Nuevo periodo"
        onClose={onClose}
        onSubmit={() => {}}
      >
        <input aria-label="Nombre" />
      </FormDrawer>
    );
  }

  it("renders a dialog with title, cancel and save when open, with no axe violations", async () => {
    const onClose = vi.fn();
    const { container } = render(<DrawerHarness open onClose={onClose} />);
    expect(screen.getByRole("dialog", { name: "Nuevo periodo" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Cancelar" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Guardar" })).toBeInTheDocument();
    const results = await runAxe(container);
    expect(results.violations).toEqual([]);
  });

  it("does not render when closed", () => {
    render(<DrawerHarness open={false} onClose={() => {}} />);
    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
  });

  it("calls onClose from the Cancel button and the close icon", async () => {
    const user = userEvent.setup();
    const onClose = vi.fn();
    render(<DrawerHarness open onClose={onClose} />);
    await user.click(screen.getByRole("button", { name: "Cancelar" }));
    await user.click(screen.getByRole("button", { name: "Cerrar formulario" }));
    expect(onClose).toHaveBeenCalledTimes(2);
  });

  it("submits the form through the Save button", async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn((event: React.FormEvent) => event.preventDefault());
    render(
      <FormDrawer open title="Nuevo periodo" onClose={() => {}} onSubmit={onSubmit}>
        <input aria-label="Nombre" />
      </FormDrawer>,
    );
    await user.click(screen.getByRole("button", { name: "Guardar" }));
    expect(onSubmit).toHaveBeenCalledTimes(1);
  });
});
