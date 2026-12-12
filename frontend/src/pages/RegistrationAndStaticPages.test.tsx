import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { describe, expect, it } from "vitest";

import { App } from "../App";
import { runAxe } from "../test/axe";

function renderApp(initialPath: string) {
  return render(
    <MemoryRouter initialEntries={[initialPath]}>
      <App />
    </MemoryRouter>,
  );
}

/**
 * R-ACC screens added around the session: trial registration (201 issues a session and lands on the
 * dashboard), the denied-access explanation and the static privacy note. Default MSW handlers are
 * signed out; the registration success case signs in through the mocked server.
 */
describe("R-ACC registration", () => {
  it("links the session screen to the trial registration", async () => {
    const { container } = renderApp("/sesion");

    expect(screen.getByRole("link", { name: "Cree una cuenta de prueba" })).toHaveAttribute(
      "href",
      "/registro",
    );
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("registers with synthetic data and lands on the dashboard", async () => {
    const user = userEvent.setup();
    const { container } = renderApp("/registro");

    await screen.findByRole("heading", { level: 1, name: "Crear cuenta de prueba" });
    await user.type(screen.getByLabelText(/^Correo electrónico/), "nuevo@example.invalid");
    await user.type(screen.getByLabelText(/^Contraseña/), "Synthetic-Pass-123!");
    await user.type(screen.getByLabelText(/^Repetir contraseña/), "Synthetic-Pass-123!");
    await user.click(screen.getByRole("button", { name: "Crear cuenta" }));

    expect(
      await screen.findByRole("heading", { level: 1, name: "Panel principal" }, { timeout: 5000 }),
    ).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("shows the translated duplicate_email problem and stays on the form", async () => {
    const user = userEvent.setup();
    const { container } = renderApp("/registro");

    await screen.findByRole("heading", { level: 1, name: "Crear cuenta de prueba" });
    await user.type(screen.getByLabelText(/^Correo electrónico/), "duplicado@example.invalid");
    await user.type(screen.getByLabelText(/^Contraseña/), "Synthetic-Pass-123!");
    await user.type(screen.getByLabelText(/^Repetir contraseña/), "Synthetic-Pass-123!");
    await user.click(screen.getByRole("button", { name: "Crear cuenta" }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Ya existe una cuenta con esa dirección de correo.",
    );
    expect(
      screen.getByRole("heading", { level: 1, name: "Crear cuenta de prueba" }),
    ).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });
});

describe("R-ACC static screens", () => {
  it("explains the denied access and offers the two ways out", async () => {
    const { container } = renderApp("/acceso-denegado");

    expect(
      await screen.findByRole("heading", { level: 1, name: "Acceso denegado" }),
    ).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Volver al panel principal" })).toHaveAttribute(
      "href",
      "/panel",
    );
    expect(screen.getByRole("button", { name: "Cerrar sesión" })).toBeInTheDocument();
    expect(screen.getByText(/no tiene permisos para la sección solicitada/)).toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("renders the privacy note without personal data", async () => {
    const { container } = renderApp("/privacidad");

    expect(
      await screen.findByRole("heading", { level: 1, name: "Privacidad y tratamiento de datos" }),
    ).toBeInTheDocument();
    expect(screen.getByText(/No se utilizan datos productivos reales/)).toBeInTheDocument();
    expect(screen.getByText(/cookie HttpOnly/)).toBeInTheDocument();
    const main = screen.getByRole("main");
    expect(within(main).getByRole("link", { name: "Mi cuenta" })).toHaveAttribute(
      "href",
      "/cuenta",
    );
    expect((await runAxe(container)).violations).toEqual([]);
  });
});
