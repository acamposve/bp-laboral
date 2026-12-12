import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it } from "vitest";

import { ReferenceDataPage } from "./ReferenceDataPage";
import { SessionProvider } from "../session/SessionContext";
import { runAxe } from "../test/axe";
import { server } from "../test/mocks/server";
import { setSyntheticSessionOverrides, setSyntheticSignedIn } from "../test/mocks/handlers";

const base = "http://localhost:3000";

/** Synthetic catalog rows of the reference tenant (A-002); invented names, no real data. */
const baseItems = [
  {
    id: 100,
    catalogType: "Competency",
    name: "Competencia sintética",
    isShared: true,
    isActive: true,
  },
  { id: 101, catalogType: "Sector", name: "Sector sintético", isShared: true, isActive: true },
  {
    id: 102,
    catalogType: "ProductService",
    name: "Producto sintético",
    isShared: true,
    isActive: true,
  },
  { id: 103, catalogType: "Glossary", name: "Glosario sintético", isShared: false, isActive: true },
];

function renderPage() {
  return render(
    <MemoryRouter>
      <SessionProvider>
        <ReferenceDataPage />
      </SessionProvider>
    </MemoryRouter>,
  );
}

async function findCatalogTable() {
  return screen.findByRole(
    "table",
    { name: /Registros del catálogo compartido/ },
    { timeout: 5000 },
  );
}

describe("R-83 reference data", () => {
  beforeEach(() => {
    setSyntheticSignedIn(true);
    // The server authorizes both policies by the PlatformAdmin role, never as a permission claim.
    setSyntheticSessionOverrides({ isPlatformAdmin: true });
  });

  it("derives the type filter from the server and filters the rendered rows", async () => {
    const user = userEvent.setup();
    const { container } = renderPage();

    const table = await findCatalogTable();
    const filter = screen.getByLabelText("Filtrar por tipo de catálogo");
    expect(
      within(filter)
        .getAllByRole("option")
        .map((option) => option.textContent),
    ).toEqual(["Todos los tipos", "Competencias", "Glosario", "Productos y servicios", "Sectores"]);

    await user.selectOptions(filter, "Sector");
    expect(within(table).getByRole("rowheader", { name: "Sector sintético" })).toBeInTheDocument();
    expect(
      within(table).queryByRole("rowheader", { name: "Competencia sintética" }),
    ).not.toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("creates a record and reloads the list from the server", async () => {
    const user = userEvent.setup();
    const created = {
      id: 500,
      catalogType: "ProductService",
      name: "Producto nuevo sintético",
      isShared: true,
      isActive: true,
    };
    let postedBody: unknown = null;
    let csrf: string | null = null;
    let getCount = 0;
    server.use(
      // The create form must use this read, not the types observed in the rows: two of the four
      // types present in `baseItems` are deliberately left out of the offered options.
      http.get(`${base}/api/v1/reference-data/types`, () =>
        HttpResponse.json({ items: ["Sector", "ProductService"] }),
      ),
      http.get(`${base}/api/v1/reference-data`, () => {
        getCount += 1;
        return HttpResponse.json({ items: getCount > 1 ? [...baseItems, created] : baseItems });
      }),
      http.post(`${base}/api/v1/reference-data`, async ({ request }) => {
        postedBody = await request.json();
        csrf = request.headers.get("x-csrf-token");
        return HttpResponse.json(created, { status: 201 });
      }),
    );

    const { container } = renderPage();
    await findCatalogTable();

    const typeSelect = await screen.findByLabelText(/^Tipo de catálogo del registro nuevo/);
    expect(
      within(typeSelect)
        .getAllByRole("option")
        .map((option) => option.textContent),
    ).toEqual(["Seleccione un tipo de catálogo", "Sectores", "Productos y servicios"]);

    await user.selectOptions(typeSelect, "ProductService");
    await user.type(
      screen.getByLabelText(/^Nombre del registro nuevo/),
      "Producto nuevo sintético",
    );
    await user.click(screen.getByLabelText("Compartido entre tenants"));
    await user.click(screen.getByRole("button", { name: "Crear registro" }));

    expect(await screen.findByText("Registro del catálogo creado.")).toBeInTheDocument();
    expect(postedBody).toEqual({
      catalogType: "ProductService",
      name: "Producto nuevo sintético",
      isShared: true,
    });
    expect(csrf).toBe("synthetic-csrf-token");
    // The new row is not computed in the browser: it comes from the read that follows the command.
    await waitFor(() => expect(getCount).toBeGreaterThan(1));
    expect(
      await screen.findByRole("rowheader", { name: "Producto nuevo sintético" }),
    ).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("creates the first record of an empty catalog with the server type list", async () => {
    const user = userEvent.setup();
    const created = {
      id: 501,
      catalogType: "Sector",
      name: "Primer sector sintético",
      isShared: true,
      isActive: true,
    };
    let createdOnServer = false;
    let postedBody: unknown = null;
    server.use(
      http.get(`${base}/api/v1/reference-data`, () =>
        HttpResponse.json({ items: createdOnServer ? [created] : [] }),
      ),
      http.post(`${base}/api/v1/reference-data`, async ({ request }) => {
        postedBody = await request.json();
        createdOnServer = true;
        return HttpResponse.json(created, { status: 201 });
      }),
    );

    const { container } = renderPage();
    expect(
      await screen.findByText("El catálogo compartido no tiene registros."),
    ).toBeInTheDocument();

    const typeSelect = await screen.findByLabelText(/^Tipo de catálogo del registro nuevo/);
    // The options come from `/reference-data/types`, so they exist although the list is empty.
    await waitFor(() =>
      expect(
        within(typeSelect)
          .getAllByRole("option")
          .map((option) => option.textContent),
      ).toEqual([
        "Seleccione un tipo de catálogo",
        "Competencias",
        "Sectores",
        "Productos y servicios",
        "Glosario",
      ]),
    );

    await user.selectOptions(typeSelect, "Sector");
    await user.type(screen.getByLabelText(/^Nombre del registro nuevo/), "Primer sector sintético");
    await user.click(screen.getByLabelText("Compartido entre tenants"));
    await user.click(screen.getByRole("button", { name: "Crear registro" }));

    expect(await screen.findByText("Registro del catálogo creado.")).toBeInTheDocument();
    expect(postedBody).toEqual({
      catalogType: "Sector",
      name: "Primer sector sintético",
      isShared: true,
    });
    expect(
      await screen.findByRole("rowheader", { name: "Primer sector sintético" }),
    ).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("disables the create form and shows the shared banner when the type read fails", async () => {
    server.use(
      http.get(`${base}/api/v1/reference-data/types`, () =>
        HttpResponse.json({ title: "Prohibido", status: 403 }, { status: 403 }),
      ),
    );

    const { container } = renderPage();
    await findCatalogTable();

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "No tiene permisos para esta operación o el tenant es de solo lectura.",
    );
    expect(screen.getByLabelText(/^Tipo de catálogo del registro nuevo/)).toBeDisabled();
    expect(screen.getByRole("button", { name: "Crear registro" })).toBeDisabled();
    expect(
      screen.getByText(
        "El alta está deshabilitada porque no se pudo cargar la lista de tipos del servidor.",
      ),
    ).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("renames a record inline and reloads the list from the server", async () => {
    const user = userEvent.setup();
    const renamed = { ...baseItems[1], name: "Sector renombrado sintético" };
    let patchedBody: unknown = null;
    let patchedPath: string | null = null;
    let renamedOnServer = false;
    server.use(
      http.get(`${base}/api/v1/reference-data`, () =>
        HttpResponse.json({
          items: renamedOnServer ? [baseItems[0], renamed, ...baseItems.slice(2)] : baseItems,
        }),
      ),
      http.patch(`${base}/api/v1/reference-data/:itemId`, async ({ request }) => {
        patchedPath = new URL(request.url).pathname;
        patchedBody = await request.json();
        renamedOnServer = true;
        return HttpResponse.json(renamed);
      }),
    );

    const { container } = renderPage();
    await findCatalogTable();

    await user.click(screen.getByRole("button", { name: "Renombrar Sector sintético" }));
    const nameInput = screen.getByLabelText(/^Nuevo nombre para Sector sintético/);
    await user.clear(nameInput);
    await user.type(nameInput, "Sector renombrado sintético");
    await user.click(screen.getByRole("button", { name: "Guardar nombre de Sector sintético" }));

    expect(await screen.findByText("Registro renombrado.")).toBeInTheDocument();
    expect(patchedPath).toBe("/api/v1/reference-data/101");
    expect(patchedBody).toEqual({ name: "Sector renombrado sintético" });
    expect(
      await screen.findByRole("rowheader", { name: "Sector renombrado sintético" }),
    ).toBeInTheDocument();
    expect(screen.queryByRole("rowheader", { name: "Sector sintético" })).not.toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("deactivates a record and renders the state the server reports after the reload", async () => {
    const user = userEvent.setup();
    const deactivated = { ...baseItems[1], isActive: false };
    let deactivatedPath: string | null = null;
    let deactivatedOnServer = false;
    server.use(
      http.get(`${base}/api/v1/reference-data`, () =>
        HttpResponse.json({
          items: deactivatedOnServer
            ? [baseItems[0], deactivated, ...baseItems.slice(2)]
            : baseItems,
        }),
      ),
      http.post(`${base}/api/v1/reference-data/:itemId/deactivate`, ({ request }) => {
        deactivatedPath = new URL(request.url).pathname;
        deactivatedOnServer = true;
        return HttpResponse.json(deactivated);
      }),
    );

    const { container } = renderPage();
    await findCatalogTable();

    await user.click(screen.getByRole("button", { name: "Desactivar Sector sintético" }));

    expect(await screen.findByText("Registro desactivado.")).toBeInTheDocument();
    expect(deactivatedPath).toBe("/api/v1/reference-data/101/deactivate");
    const row = (await screen.findByRole("rowheader", { name: "Sector sintético" })).closest("tr");
    expect(row).not.toBeNull();
    expect(
      await screen.findByRole("button", { name: "Activar Sector sintético" }),
    ).toBeInTheDocument();
    expect(within(row as HTMLElement).getByText("Inactivo")).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("offers no control and explains the missing platform role", async () => {
    setSyntheticSessionOverrides({ isPlatformAdmin: false });
    let requested = false;
    server.use(
      http.get(`${base}/api/v1/reference-data`, () => {
        requested = true;
        return HttpResponse.json({ items: baseItems });
      }),
    );

    const { container } = renderPage();

    expect(
      await screen.findByText(/solo está disponible para el rol de administrador de plataforma/),
    ).toBeInTheDocument();
    expect(requested).toBe(false);
    expect(screen.queryByRole("table")).not.toBeInTheDocument();
    expect(screen.queryByRole("button")).not.toBeInTheDocument();
    expect(screen.queryByLabelText("Filtrar por tipo de catálogo")).not.toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });
});
