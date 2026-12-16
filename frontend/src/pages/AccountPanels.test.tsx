import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it } from "vitest";

import { AccountPage } from "./WorkspacePages";
import { SessionProvider } from "../session/SessionContext";
import { runAxe } from "../test/axe";
import { server } from "../test/mocks/server";
import { setSyntheticSignedIn, syntheticSession } from "../test/mocks/handlers";

const base = "http://localhost:3000";
const CURRENT_PASSWORD = "Synthetic-Pass-123!";

const updatedProfile = {
  userId: 1,
  email: "correo-nuevo@example.invalid",
  role: "TenantAdmin",
  status: "Active",
  isTrial: false,
  trialEndsAtUtc: null,
  tenantId: 1000,
  tenantKind: "Customer",
};

function renderPage() {
  return render(
    <MemoryRouter>
      <SessionProvider>
        <AccountPage />
      </SessionProvider>
    </MemoryRouter>,
  );
}

async function emailForm(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByRole("tab", { name: "Seguridad" }));
  await user.click(screen.getByRole("button", { name: "Cambiar correo" }));
  return screen.getByRole("dialog", { name: "Cambio de correo electrónico" });
}

async function passwordForm(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByRole("tab", { name: "Seguridad" }));
  await user.click(screen.getByRole("button", { name: "Cambiar contraseña" }));
  return screen.getByRole("dialog", { name: "Cambio de contraseña" });
}

describe("R-ACC account credential forms", () => {
  beforeEach(() => setSyntheticSignedIn(true));

  it("changes the email, shows the returned profile and refreshes the session", async () => {
    const user = userEvent.setup();
    let postedBody: unknown = null;
    let csrf: string | null = null;
    let sessionReads = 0;
    server.use(
      http.get(`${base}/api/v1/session`, () => {
        sessionReads += 1;
        return HttpResponse.json(syntheticSession());
      }),
      http.put(`${base}/api/v1/account/email`, async ({ request }) => {
        postedBody = await request.json();
        csrf = request.headers.get("x-csrf-token");
        return HttpResponse.json({ profile: updatedProfile, csrfToken: "synthetic-csrf-token" });
      }),
    );

    const { container } = renderPage();
    expect(await screen.findByText("usuario@example.invalid")).toBeInTheDocument();

    const form = await emailForm(user);
    await user.type(within(form).getByLabelText(/^Contraseña actual/), CURRENT_PASSWORD);
    await user.type(within(form).getByLabelText(/^Correo nuevo/), "correo-nuevo@example.invalid");
    await user.click(within(form).getByRole("button", { name: "Cambiar correo" }));

    expect(await screen.findByText("Correo electrónico actualizado.")).toBeInTheDocument();
    await user.click(within(form).getByRole("button", { name: "Cerrar formulario" }));
    await waitFor(() =>
      expect(
        screen.queryByRole("dialog", { name: "Cambio de correo electrónico" }),
      ).not.toBeInTheDocument(),
    );
    await user.click(screen.getByRole("tab", { name: "Perfil" }));
    expect(await screen.findByText("correo-nuevo@example.invalid")).toBeInTheDocument();
    expect(postedBody).toEqual({
      currentPassword: CURRENT_PASSWORD,
      email: "correo-nuevo@example.invalid",
    });
    expect(csrf).toBe("synthetic-csrf-token");
    // The email changes the identity the session shows, so the context is re-read from the server.
    await waitFor(() => expect(sessionReads).toBeGreaterThanOrEqual(2));
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("shows the translated invalid_current_password problem and keeps the profile", async () => {
    const user = userEvent.setup();
    const { container } = renderPage();
    expect(await screen.findByText("usuario@example.invalid")).toBeInTheDocument();

    const form = await emailForm(user);
    await user.type(within(form).getByLabelText(/^Contraseña actual/), "Otra-Pass-999!");
    await user.type(within(form).getByLabelText(/^Correo nuevo/), "correo-nuevo@example.invalid");
    await user.click(within(form).getByRole("button", { name: "Cambiar correo" }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "La contraseña actual no coincide. No se cambió nada.",
    );
    await user.click(within(form).getByRole("button", { name: "Cerrar formulario" }));
    await waitFor(() =>
      expect(
        screen.queryByRole("dialog", { name: "Cambio de correo electrónico" }),
      ).not.toBeInTheDocument(),
    );
    await user.click(screen.getByRole("tab", { name: "Perfil" }));
    expect(screen.getByText("usuario@example.invalid")).toBeInTheDocument();
    expect(screen.queryByText("correo-nuevo@example.invalid")).not.toBeInTheDocument();
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("changes the password, clears the form and confirms the result", async () => {
    const user = userEvent.setup();
    let postedBody: unknown = null;
    server.use(
      http.post(`${base}/api/v1/account/password`, async ({ request }) => {
        postedBody = await request.json();
        return HttpResponse.json({
          profile: {
            userId: 1,
            email: "usuario@example.invalid",
            role: "TenantAdmin",
            status: "Active",
            isTrial: false,
            trialEndsAtUtc: null,
            tenantId: 1000,
            tenantKind: "Customer",
          },
          csrfToken: "synthetic-csrf-token",
        });
      }),
    );

    const { container } = renderPage();
    await screen.findByText("usuario@example.invalid");
    const form = await passwordForm(user);
    await user.type(within(form).getByLabelText(/^Contraseña actual/), CURRENT_PASSWORD);
    await user.type(within(form).getByLabelText(/^Contraseña nueva/), "Synthetic-New-Pass-456!");
    await user.type(
      within(form).getByLabelText(/^Repetir contraseña nueva/),
      "Synthetic-New-Pass-456!",
    );
    await user.click(within(form).getByRole("button", { name: "Cambiar contraseña" }));

    expect(await screen.findByText("Contraseña actualizada.")).toBeInTheDocument();
    expect(postedBody).toEqual({
      currentPassword: CURRENT_PASSWORD,
      newPassword: "Synthetic-New-Pass-456!",
    });
    expect(within(form).getByLabelText(/^Contraseña actual/)).toHaveValue("");
    expect(within(form).getByLabelText(/^Contraseña nueva/)).toHaveValue("");
    expect(within(form).getByLabelText(/^Repetir contraseña nueva/)).toHaveValue("");
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("rejects two different new passwords in the browser without calling the server", async () => {
    const user = userEvent.setup();
    let called = false;
    server.use(
      http.post(`${base}/api/v1/account/password`, () => {
        called = true;
        return HttpResponse.json({}, { status: 500 });
      }),
    );

    const { container } = renderPage();
    await screen.findByText("usuario@example.invalid");
    const form = await passwordForm(user);
    await user.type(within(form).getByLabelText(/^Contraseña actual/), CURRENT_PASSWORD);
    await user.type(within(form).getByLabelText(/^Contraseña nueva/), "Synthetic-New-Pass-456!");
    await user.type(
      within(form).getByLabelText(/^Repetir contraseña nueva/),
      "Synthetic-Other-Pass-789!",
    );
    await user.click(within(form).getByRole("button", { name: "Cambiar contraseña" }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Las contraseñas nuevas no coinciden.",
    );
    expect(called).toBe(false);
    expect((await runAxe(container)).violations).toEqual([]);
  });

  it("shows the server weak_password problem instead of enforcing a local policy", async () => {
    const user = userEvent.setup();
    const { container } = renderPage();
    await screen.findByText("usuario@example.invalid");
    const form = await passwordForm(user);
    // The browser only compares the two values; the length policy is decided by the server.
    await user.type(within(form).getByLabelText(/^Contraseña actual/), CURRENT_PASSWORD);
    await user.type(within(form).getByLabelText(/^Contraseña nueva/), "corta");
    await user.type(within(form).getByLabelText(/^Repetir contraseña nueva/), "corta");
    await user.click(within(form).getByRole("button", { name: "Cambiar contraseña" }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "La contraseña nueva no cumple la política mínima de longitud y composición.",
    );
    expect((await runAxe(container)).violations).toEqual([]);
  });
});
