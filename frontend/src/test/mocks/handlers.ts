import { http, HttpResponse } from "msw";

/** Synthetic-only API mocks (A-002); no real credentials or tenant data. */
const syntheticSession = {
  identity: { userId: 1, displayName: "Usuario sintético", roles: ["TenantAdmin"] },
  tenant: {
    tenantId: 1000,
    kind: "Customer",
    isPlatformAdmin: false,
    isReference: false,
    isReadOnly: false,
  },
  permissions: ["Benefits.Read", "Benefits.Manage", "Companies.Read"],
  csrfToken: "synthetic-csrf-token",
};

let signedIn = false;

export function resetSyntheticSession(): void {
  signedIn = false;
}

export const handlers = [
  http.get("http://localhost:3000/api/v1/auth/csrf", () =>
    HttpResponse.json({ token: "synthetic-csrf-token" }),
  ),
  http.get("http://localhost:3000/api/v1/session", () =>
    signedIn
      ? HttpResponse.json(syntheticSession)
      : HttpResponse.json(
          { title: "No autenticado", status: 401, detail: "Sesión no iniciada." },
          { status: 401 },
        ),
  ),
  http.post("http://localhost:3000/api/v1/auth/sign-in", async ({ request }) => {
    if (request.headers.get("x-csrf-token") !== "synthetic-csrf-token") {
      return HttpResponse.json({ title: "CSRF", status: 400 }, { status: 400 });
    }
    const body = (await request.json()) as { email?: string; password?: string };
    if (body.email === "test@example.invalid" && body.password === "Synthetic-Pass-123!") {
      signedIn = true;
      return HttpResponse.json(syntheticSession);
    }
    return HttpResponse.json(
      { title: "No se pudo iniciar sesión", status: 401, detail: "Credenciales inválidas." },
      { status: 401 },
    );
  }),
  http.post("http://localhost:3000/api/v1/auth/sign-out", () => {
    signedIn = false;
    return HttpResponse.json({ csrfToken: "synthetic-csrf-token" });
  }),
];
