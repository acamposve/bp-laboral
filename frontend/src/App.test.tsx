import { render, screen, waitFor } from "@testing-library/react";
import { http, HttpResponse } from "msw";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { describe, expect, it } from "vitest";

import { App } from "./App";
import { server } from "./test/mocks/server";
import { runAxe } from "./test/axe";

function renderApp(initialPath = "/") {
  return render(
    <MemoryRouter initialEntries={[initialPath]}>
      <App />
    </MemoryRouter>,
  );
}

describe("App shell (F1)", () => {
  it("renders the dashboard with Spanish heading and skip link", async () => {
    renderApp("/panel");

    expect(
      await screen.findByRole("heading", { level: 1, name: "Panel principal" }),
    ).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Saltar al contenido principal" })).toBeInTheDocument();
    expect(screen.getByRole("navigation", { name: "Navegación principal" })).toBeInTheDocument();
  });

  it("renders the sign-in form with associated labels", () => {
    renderApp("/sesion");

    const emailInput = screen.getByLabelText("Correo electrónico");
    const credentialInput = screen.getByLabelText("Contraseña");
    expect(emailInput).toBeRequired();
    expect(credentialInput).toHaveAttribute("type", "password");
    expect(screen.getByRole("button", { name: "Ingresar" })).toBeInTheDocument();
  });

  it("renders no inline scripts or inline event handlers (script-src 'self')", () => {
    const { container } = renderApp("/sesion");

    // A-006 permits the runtime style injection Emotion needs, but script-src stays 'self':
    // React/MUI must never inject a script element or an inline on* handler.
    expect(container.querySelectorAll("script")).toHaveLength(0);
    for (const element of Array.from(container.querySelectorAll("*"))) {
      for (const attribute of Array.from(element.attributes)) {
        expect(attribute.name.toLowerCase().startsWith("on")).toBe(false);
      }
    }
  });

  it("renders the navigation drawer and breadcrumbs", () => {
    renderApp("/panel");

    expect(screen.getByRole("navigation", { name: "Navegación principal" })).toBeInTheDocument();
    expect(screen.getByRole("navigation", { name: "Ruta de navegación" })).toBeInTheDocument();
  });

  it("renders the tenant context empty state", async () => {
    renderApp("/tenant");

    expect(
      screen.getByRole("heading", { level: 1, name: "Contexto de empresa" }),
    ).toBeInTheDocument();
    expect(await screen.findByText("Sin contexto de tenant")).toBeInTheDocument();
  });

  it("renders a 404 screen with a way back", () => {
    renderApp("/ruta-inexistente");

    expect(
      screen.getByRole("heading", { level: 1, name: "Página no encontrada" }),
    ).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Volver al panel principal" })).toBeInTheDocument();
  });

  it("marks the active navigation item with aria-current", () => {
    renderApp("/panel");

    const activeLink = screen.getByRole("link", { name: "Panel" });
    expect(activeLink).toHaveAttribute("aria-current", "page");
  });

  it("has no axe violations on the dashboard (WCAG 2.2 AA)", async () => {
    const { container } = renderApp("/panel");
    const results = await runAxe(container);
    expect(results.violations).toEqual([]);
  });

  it("has no axe violations on the sign-in screen (WCAG 2.2 AA)", async () => {
    const { container } = renderApp("/sesion");
    const results = await runAxe(container);
    expect(results.violations).toEqual([]);
  });

  it("has no axe violations on the tenant context screen (WCAG 2.2 AA)", async () => {
    const { container } = renderApp("/tenant");
    await screen.findByText("Sin contexto de tenant");
    const results = await runAxe(container);
    expect(results.violations).toEqual([]);
  });

  it("signs in with synthetic credentials and shows the tenant context", async () => {
    const user = userEvent.setup();
    renderApp("/sesion");

    await user.type(screen.getByLabelText("Correo electrónico"), "test@example.invalid");
    await user.type(screen.getByLabelText("Contraseña"), "Synthetic-Pass-123!");
    await user.click(screen.getByRole("button", { name: "Ingresar" }));

    await screen.findByRole("heading", { level: 1, name: "Panel principal" });
    await waitFor(() => expect(screen.getByText("1000 · Customer")).toBeInTheDocument());
  });

  it("renders a 403 session error as an accessible Spanish alert", async () => {
    server.use(
      http.get("http://localhost:3000/api/v1/session", () =>
        HttpResponse.json({ title: "Prohibido", status: 403 }, { status: 403 }),
      ),
    );
    renderApp("/panel");

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "No tiene permisos para esta operación.",
    );
  });

  it("announces invalid credentials with role=alert", async () => {
    const user = userEvent.setup();
    renderApp("/sesion");

    await user.type(screen.getByLabelText("Correo electrónico"), "test@example.invalid");
    await user.type(screen.getByLabelText("Contraseña"), "Wrong-Pass-123!");
    await user.click(screen.getByRole("button", { name: "Ingresar" }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "La sesión no está iniciada o expiró.",
    );
  });
});
