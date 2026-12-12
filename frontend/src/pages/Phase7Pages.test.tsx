import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it } from "vitest";

import { mutationMessage } from "../api/commands";
import { DocumentsPage, ImportsPage, OnboardingPage } from "./Phase7Pages";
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
 * The import report summary is a `<dl>`: each term (`dt`) is followed by its value (`dd`). The
 * helper keeps the assertion readable without depending on the order of the surrounding markup.
 */
function definitionValue(scope: HTMLElement, term: string): string {
  return within(scope).getByText(term).nextElementSibling?.textContent ?? "";
}

/**
 * Metadata of the multipart part named `file`, the name the upload contract declares. Only the size
 * is read: the screen must never inspect, parse or validate the bytes it forwards, and the test
 * proves the same. (The jsdom/undici pair re-serializes the picked file part with the generic name
 * `blob`, so the client-side file name is not asserted here.)
 */
async function multipartPartSize(request: Request): Promise<number | null> {
  const part = (await request.formData()).get("file");
  return part === null || typeof part === "string" ? null : part.size;
}

/**
 * F7 screens: onboarding, the two staged imports and the document section. Every case runs against
 * the synthetic fixtures and synthetic API mocks (A-002). The assertions pin that the browser only
 * forwards what the user chose — the catalog ids, the file, the numeric command values — and that
 * every number, size and status the screens render is the one the server sent.
 */
describe("F7 onboarding", () => {
  beforeEach(() => setSyntheticSignedIn(true));

  it("offers the server catalogs and posts the numeric ids with the CSRF token", async () => {
    const user = userEvent.setup();
    let sent: unknown = null;
    let csrf: string | null = null;
    server.use(
      http.post(`${base}/api/v1/company/onboarding`, async ({ request }) => {
        csrf = request.headers.get("x-csrf-token");
        sent = await request.json();
        return HttpResponse.json({
          companyId: 500,
          name: "Empresa nueva",
          sectors: ["Sector sintético"],
          productServices: ["Producto sintético"],
          scales: [],
        });
      }),
    );

    const { container } = renderPage(<OnboardingPage />);
    const nameInput = await screen.findByLabelText(/Nombre de la empresa/, { selector: "input" });
    const sector = screen.getByLabelText(/Sector/, { selector: "select" });
    const productService = screen.getByLabelText(/Producto o servicio/, { selector: "select" });

    // The selects are populated from the mocked shared catalogs, never from a hard-coded list.
    expect(
      within(sector)
        .getAllByRole("option")
        .map((option) => option.textContent),
    ).toEqual(["Seleccione un sector", "Sector sintético", "Sector secundario sintético"]);
    expect(
      within(productService)
        .getAllByRole("option")
        .map((option) => option.textContent),
    ).toEqual(["Seleccione un producto o servicio", "Producto sintético"]);

    await user.type(nameInput, "  Empresa nueva  ");
    await user.selectOptions(sector, "100");
    await user.selectOptions(productService, "102");
    await user.click(screen.getByRole("button", { name: "Crear empresa" }));

    expect(await screen.findByText("Empresa configurada.")).toBeInTheDocument();
    // The catalog ids travel as numbers, as the request contract declares them.
    expect(sent).toEqual({ name: "Empresa nueva", sectorId: 100, productServiceId: 102 });
    expect(csrf).toBe("synthetic-csrf-token");
    expect(
      screen.getByRole("link", { name: "Continuar en la pantalla de la empresa" }),
    ).toHaveAttribute("href", "/empresa");
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("announces a 409 through the shared alert instead of the server detail", async () => {
    const user = userEvent.setup();
    server.use(
      http.post(`${base}/api/v1/company/onboarding`, () =>
        HttpResponse.json(
          {
            title: "Empresa ya configurada",
            status: 409,
            detail: "El tenant activo ya tiene una empresa configurada.",
          },
          { status: 409 },
        ),
      ),
    );

    const { container } = renderPage(<OnboardingPage />);
    await user.type(
      await screen.findByLabelText(/Nombre de la empresa/, { selector: "input" }),
      "Empresa nueva",
    );
    await user.selectOptions(screen.getByLabelText(/Sector/, { selector: "select" }), "100");
    await user.selectOptions(
      screen.getByLabelText(/Producto o servicio/, { selector: "select" }),
      "102",
    );
    await user.click(screen.getByRole("button", { name: "Crear empresa" }));

    expect(await screen.findByRole("alert")).toHaveTextContent(mutationMessage(409));
    expect(screen.queryByText(/ya tiene una empresa configurada/)).not.toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("validates the empty catalog choice before sending anything", async () => {
    const user = userEvent.setup();
    let submitted = false;
    server.use(
      http.post(`${base}/api/v1/company/onboarding`, () => {
        submitted = true;
        return HttpResponse.json({}, { status: 500 });
      }),
    );

    const { container } = renderPage(<OnboardingPage />);
    await user.type(
      await screen.findByLabelText(/Nombre de la empresa/, { selector: "input" }),
      "Empresa nueva",
    );
    await user.click(screen.getByRole("button", { name: "Crear empresa" }));

    const alerts = await screen.findAllByRole("alert");
    expect(alerts.map((alert) => alert.textContent)).toEqual([
      "Seleccione un sector del catálogo compartido.",
      "Seleccione un producto o servicio del catálogo compartido.",
    ]);
    expect(submitted).toBe(false);
    expect((await runAxe(container)).violations).toEqual([]);
  });
});

describe("F7 staged imports", () => {
  beforeEach(() => {
    setSyntheticSignedIn(true);
    // The import endpoints require the platform-admin-only policy, which the server authorizes by
    // role and never as a permission claim, so the synthetic session identifies the admin instead.
    setSyntheticSessionOverrides({ isPlatformAdmin: true });
  });

  it("posts the chosen file as multipart and renders the Slice 2 report", async () => {
    const user = userEvent.setup();
    let path: string | null = null;
    let contentType: string | null = null;
    let partSize: number | null = null;
    server.use(
      http.post(`${base}/api/v1/imports/slice2`, async ({ request }) => {
        path = new URL(request.url).pathname;
        contentType = request.headers.get("content-type");
        partSize = await multipartPartSize(request);
        return HttpResponse.json({
          kind: "Slice2",
          batchId: "11111111-1111-4111-8111-111111111111",
          inputSha256: "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef",
          inputRows: 12,
          acceptedRows: 10,
          quarantinedRows: 2,
          byEntity: [{ entityType: "Department", accepted: 4, quarantined: 1 }],
          byReason: [{ reason: "Sector desconocido", count: 2 }],
          wasIdempotentReplay: false,
          completedAtUtc: "2026-12-12T00:00:00Z",
        });
      }),
    );

    const { container } = renderPage(<ImportsPage />);
    const input = await screen.findByLabelText(/Archivo Slice 2/, { selector: "input" });
    await user.upload(input, new File(["a,b\n1,2"], "slice2-sintetico.csv", { type: "text/csv" }));
    await user.click(screen.getByRole("button", { name: "Importar Slice 2" }));

    expect(await screen.findByText("Importación Slice 2 procesada.")).toBeInTheDocument();
    expect(path).toBe("/api/v1/imports/slice2");
    // The boundary is set by the browser: the command never writes the `Content-Type` itself.
    expect(contentType).toMatch(/^multipart\/form-data; boundary=/);
    // The picked file travelled as the `file` part (7 bytes of the synthetic CSV).
    expect(partSize).toBe(7);

    const report = screen.getByRole("region", { name: "Resultado de la importación Slice 2" });
    expect(definitionValue(report, "Filas de entrada")).toBe("12");
    expect(definitionValue(report, "Filas aceptadas")).toBe("10");
    expect(definitionValue(report, "Filas en cuarentena")).toBe("2");
    expect(definitionValue(report, "Repetición idempotente")).toBe("no");

    const reasons = within(report).getByRole("table", { name: /Filas en cuarentena por motivo/ });
    expect(
      within(reasons).getByRole("rowheader", { name: "Sector desconocido" }),
    ).toBeInTheDocument();
    expect(within(reasons).getByRole("cell", { name: "2" })).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("renders the benefits report with the entity table", async () => {
    const user = userEvent.setup();
    let path: string | null = null;
    server.use(
      http.post(`${base}/api/v1/imports/benefits`, ({ request }) => {
        path = new URL(request.url).pathname;
        return HttpResponse.json({
          kind: "Benefits",
          batchId: "22222222-2222-4222-8222-222222222222",
          inputSha256: "fedcba9876543210fedcba9876543210fedcba9876543210fedcba9876543210",
          inputRows: 20,
          acceptedRows: 17,
          quarantinedRows: 3,
          byEntity: [
            { entityType: "BenefitRow", accepted: 11, quarantined: 2 },
            { entityType: "ArchivedBenefitRow", accepted: 6, quarantined: 1 },
          ],
          byReason: [{ reason: "Periodo archivado", count: 3 }],
          wasIdempotentReplay: true,
          completedAtUtc: "2026-12-12T00:00:00Z",
        });
      }),
    );

    const { container } = renderPage(<ImportsPage />);
    const input = await screen.findByLabelText(/Archivo de beneficios/, { selector: "input" });
    await user.upload(
      input,
      new File(["beneficio,monto"], "beneficios-sintetico.csv", { type: "text/csv" }),
    );
    await user.click(screen.getByRole("button", { name: "Importar beneficios" }));

    expect(await screen.findByText("Importación de beneficios procesada.")).toBeInTheDocument();
    expect(path).toBe("/api/v1/imports/benefits");

    const report = screen.getByRole("region", {
      name: "Resultado de la importación de beneficios",
    });
    expect(definitionValue(report, "Filas aceptadas")).toBe("17");
    expect(definitionValue(report, "Repetición idempotente")).toBe("sí");

    const entities = within(report).getByRole("table", { name: /Filas por entidad/ });
    expect(within(entities).getByRole("rowheader", { name: "BenefitRow" })).toBeInTheDocument();
    expect(
      within(entities).getByRole("rowheader", { name: "ArchivedBenefitRow" }),
    ).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("reports an empty quarantine with a status line instead of a table", async () => {
    const user = userEvent.setup();
    server.use(
      http.post(`${base}/api/v1/imports/slice2`, () =>
        HttpResponse.json({
          kind: "Slice2",
          batchId: "33333333-3333-4333-8333-333333333333",
          inputSha256: "0000000000000000000000000000000000000000000000000000000000000000",
          inputRows: 4,
          acceptedRows: 4,
          quarantinedRows: 0,
          byEntity: [],
          byReason: [],
          wasIdempotentReplay: false,
          completedAtUtc: "2026-12-12T00:00:00Z",
        }),
      ),
    );

    const { container } = renderPage(<ImportsPage />);
    await user.upload(
      await screen.findByLabelText(/Archivo Slice 2/, { selector: "input" }),
      new File(["a,b"], "slice2-limpio.csv", { type: "text/csv" }),
    );
    await user.click(screen.getByRole("button", { name: "Importar Slice 2" }));

    expect(await screen.findByText("Sin filas en cuarentena.")).toBeInTheDocument();
    expect(
      screen.queryByRole("table", { name: /Filas en cuarentena por motivo/ }),
    ).not.toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("shows a validation alert and sends nothing when no file is selected", async () => {
    const user = userEvent.setup();
    let submitted = false;
    server.use(
      http.post(`${base}/api/v1/imports/benefits`, () => {
        submitted = true;
        return HttpResponse.json({}, { status: 500 });
      }),
    );

    const { container } = renderPage(<ImportsPage />);
    await screen.findByRole("button", { name: "Importar beneficios" });
    await user.click(screen.getByRole("button", { name: "Importar beneficios" }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Seleccione un archivo para importar.",
    );
    expect(submitted).toBe(false);
    expect((await runAxe(container)).violations).toEqual([]);
  });
});

describe("F7 documents", () => {
  beforeEach(() => setSyntheticSignedIn(true));

  it("lists the documents and links the download to the content endpoint", async () => {
    const { container } = renderPage(<DocumentsPage />);

    const table = await screen.findByRole("table", { name: /Documentos del tenant activo/ });
    expect(
      within(table).getByRole("rowheader", { name: "documento-sintetico.pdf" }),
    ).toBeInTheDocument();
    expect(within(table).getByText("application/pdf")).toBeInTheDocument();
    expect(within(table).getByText("2.048 B")).toBeInTheDocument();
    expect(within(table).getByText("Activo")).toBeInTheDocument();
    // Same-origin href: the session cookie travels with the download, no blob URL is built.
    expect(
      within(table).getByRole("link", { name: "Descargar documento-sintetico.pdf" }),
    ).toHaveAttribute("href", "/api/v1/catalogs/documents/200/content");
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("uploads a document as multipart and confirms the result", async () => {
    const user = userEvent.setup();
    let path: string | null = null;
    let contentType: string | null = null;
    let partSize: number | null = null;
    server.use(
      http.post(`${base}/api/v1/catalogs/documents`, async ({ request }) => {
        path = new URL(request.url).pathname;
        contentType = request.headers.get("content-type");
        partSize = await multipartPartSize(request);
        return HttpResponse.json({
          id: 201,
          originalName: "nota-sintetica.pdf",
          contentType: "application/pdf",
          sizeBytes: 1024,
          uploadedAtUtc: "2026-12-12T00:00:00Z",
          isActive: true,
        });
      }),
    );

    const { container } = renderPage(<DocumentsPage />);
    const input = await screen.findByLabelText(/Archivo del documento/, { selector: "input" });
    await user.upload(
      input,
      new File(["%PDF-1.7"], "nota-sintetica.pdf", { type: "application/pdf" }),
    );
    await user.click(screen.getByRole("button", { name: "Subir documento" }));

    expect(await screen.findByText("Documento subido correctamente.")).toBeInTheDocument();
    expect(path).toBe("/api/v1/catalogs/documents");
    expect(contentType).toMatch(/^multipart\/form-data; boundary=/);
    // The picked file travelled as the `file` part (8 bytes of the synthetic PDF header).
    expect(partSize).toBe(8);
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("deactivates a document through the 204 command", async () => {
    const user = userEvent.setup();
    let path: string | null = null;
    let csrf: string | null = null;
    server.use(
      http.post(`${base}/api/v1/catalogs/documents/:documentId/deactivate`, ({ request }) => {
        path = new URL(request.url).pathname;
        csrf = request.headers.get("x-csrf-token");
        // Active-only read model: 204 with no body.
        return new HttpResponse(null, { status: 204 });
      }),
    );

    const { container } = renderPage(<DocumentsPage />);
    await screen.findByRole("table", { name: /Documentos del tenant activo/ });
    await user.selectOptions(screen.getByLabelText(/Documento a desactivar/), "200");
    await user.click(screen.getByRole("button", { name: "Desactivar documento" }));

    expect(await screen.findByText("Documento desactivado.")).toBeInTheDocument();
    expect(path).toBe("/api/v1/catalogs/documents/200/deactivate");
    expect(csrf).toBe("synthetic-csrf-token");
    expect((await runAxe(container)).violations).toEqual([]);
  });
});

describe("F7 write authorization", () => {
  beforeEach(() => setSyntheticSignedIn(true));

  it("offers no write control and explains the read-only tenant", async () => {
    setSyntheticSessionOverrides({ isReadOnly: true, isReference: true, isPlatformAdmin: true });

    // Each page is rendered, asserted and unmounted on its own so the axe scan sees one document.
    const imports = renderPage(<ImportsPage />);
    // The session loads asynchronously: wait for the read-only explanation before asserting.
    const importNotices = await imports.findAllByText(
      /Las acciones de escritura están deshabilitadas/,
    );
    expect(importNotices).toHaveLength(2);
    expect(imports.queryByRole("button", { name: "Importar Slice 2" })).not.toBeInTheDocument();
    expect(imports.queryByRole("button", { name: "Importar beneficios" })).not.toBeInTheDocument();
    expect(imports.queryByLabelText(/Archivo Slice 2/)).not.toBeInTheDocument();
    expect((await runAxe(imports.container)).violations).toEqual([]);
    imports.unmount();

    const documents = renderPage(<DocumentsPage />);
    const documentNotices = await documents.findAllByText(
      /Las acciones de escritura están deshabilitadas/,
    );
    expect(documentNotices).toHaveLength(2);
    await documents.findByRole("table", { name: /Documentos del tenant activo/ });
    expect(documents.queryByRole("button", { name: "Subir documento" })).not.toBeInTheDocument();
    expect(
      documents.queryByRole("button", { name: "Desactivar documento" }),
    ).not.toBeInTheDocument();
    expect((await runAxe(documents.container)).violations).toEqual([]);
  });

  it("does not open the import form for a session that only carries the platform permission name", async () => {
    // The server authorizes `Platform.Manage` with the `PlatformAdmin` role and never emits it as a
    // permission claim, so the name alone must not unlock the platform write surface.
    setSyntheticSessionOverrides({ permissions: ["PlatformManage"] });

    const { container } = renderPage(<ImportsPage />);
    await screen.findAllByText(/Su rol no incluye permiso de escritura/);

    expect(screen.queryByRole("button", { name: "Importar Slice 2" })).not.toBeInTheDocument();
    expect(screen.queryByLabelText(/Archivo Slice 2/)).not.toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("renders no form on the panels whose permission the session lacks", async () => {
    setSyntheticSessionOverrides({ permissions: [] });

    const imports = renderPage(<ImportsPage />);
    await imports.findByRole("heading", { level: 1, name: "Importaciones" });
    expect(imports.queryByRole("button")).not.toBeInTheDocument();
    expect(imports.container.querySelectorAll('input[type="file"]')).toHaveLength(0);
    expect(await imports.findAllByText(/Su rol no incluye permiso de escritura/)).toHaveLength(2);
    expect((await runAxe(imports.container)).violations).toEqual([]);
    imports.unmount();

    const onboarding = renderPage(<OnboardingPage />);
    await onboarding.findByText(/Su rol no incluye permiso de escritura/);
    expect(onboarding.queryByRole("button", { name: "Crear empresa" })).not.toBeInTheDocument();
    expect((await runAxe(onboarding.container)).violations).toEqual([]);
  });
});
