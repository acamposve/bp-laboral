import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { MemoryRouter } from "react-router";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { ResultsPage } from "./DomainPages";
import { SessionProvider } from "../session/SessionContext";
import { runAxe } from "../test/axe";
import { server } from "../test/mocks/server";
import { setSyntheticSessionOverrides, setSyntheticSignedIn } from "../test/mocks/handlers";

const base = "http://localhost:3000";

function renderResults() {
  return render(
    <MemoryRouter>
      <SessionProvider>
        <ResultsPage />
      </SessionProvider>
    </MemoryRouter>,
  );
}

describe("T3-15 CSV export action", () => {
  const createObjectURL = vi.fn(() => "blob:synthetic");
  const revokeObjectURL = vi.fn();
  let clickedDownload: string | null = null;

  beforeEach(() => {
    setSyntheticSignedIn(true);
    clickedDownload = null;
    Object.defineProperty(URL, "createObjectURL", { configurable: true, value: createObjectURL });
    Object.defineProperty(URL, "revokeObjectURL", { configurable: true, value: revokeObjectURL });
    vi.spyOn(HTMLAnchorElement.prototype, "click").mockImplementation(function (
      this: HTMLAnchorElement,
    ) {
      clickedDownload = this.download;
    });
  });

  afterEach(() => {
    vi.restoreAllMocks();
    delete (URL as unknown as { createObjectURL?: unknown }).createObjectURL;
    delete (URL as unknown as { revokeObjectURL?: unknown }).revokeObjectURL;
  });

  it("posts with the CSRF token, downloads the returned CSV and passes axe", async () => {
    const user = userEvent.setup();
    let csrf: string | null = null;
    server.use(
      http.post(`${base}/api/v1/exports/results/:periodId`, ({ request }) => {
        csrf = request.headers.get("x-csrf-token");
        return new HttpResponse('"periodo","cargo"\r\n"2026-01","Analista sintético"\r\n', {
          status: 200,
          headers: {
            "Content-Type": "text/csv; charset=utf-8",
            "Content-Disposition": 'attachment; filename="resultados-1.csv"',
          },
        });
      }),
    );

    const { container } = renderResults();
    await screen.findByRole("table", { name: /Resultados por cargo/ });

    await user.click(screen.getByRole("button", { name: "Exportar CSV" }));

    expect(await screen.findByText("CSV descargado.")).toBeInTheDocument();
    expect(csrf).toBe("synthetic-csrf-token");
    expect(createObjectURL).toHaveBeenCalledOnce();
    expect(revokeObjectURL).toHaveBeenCalledOnce();
    expect(clickedDownload).toBe("resultados-1.csv");
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("announces a forbidden export without leaking server text", async () => {
    const user = userEvent.setup();
    server.use(
      http.post(`${base}/api/v1/exports/results/:periodId`, () =>
        HttpResponse.json(
          { title: "Tenant de referencia", status: 403, code: "export_reference_tenant" },
          { status: 403 },
        ),
      ),
    );

    renderResults();
    await screen.findByRole("table", { name: /Resultados por cargo/ });
    await user.click(screen.getByRole("button", { name: "Exportar CSV" }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "No tiene permisos para exportar este contenido.",
    );
    expect(createObjectURL).not.toHaveBeenCalled();
  });

  it("hides the export action on a read-only reference tenant", async () => {
    setSyntheticSessionOverrides({ isReadOnly: true, isReference: true });

    renderResults();
    await screen.findByRole("table", { name: /Resultados por cargo/ });

    expect(screen.queryByRole("button", { name: "Exportar CSV" })).not.toBeInTheDocument();
  });
});
