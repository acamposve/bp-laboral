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

export function setSyntheticSignedIn(value: boolean): void {
  signedIn = value;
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
  http.get("http://localhost:3000/api/v1/organization", () =>
    HttpResponse.json([
      { id: 1, name: "Administración sintética", category: "Administrative", isActive: true,
        jobs: [{ id: 10, name: "Analista sintético", parentJobId: null, parentName: null, score: 500, grade: "G5", isActive: true }] },
    ]),
  ),
  http.get("http://localhost:3000/api/v1/valuations", () =>
    HttpResponse.json([
      { jobRoleId: 10, jobName: "Analista sintético", departmentName: "Administración sintética", category: "Administrative", score: 500, grade: "G5", hasValuation: true, provenance: "Detailed", gradeStatus: "Derived", isStale: false, evaluatedAtUtc: "2026-12-11T00:00:00Z" },
    ]),
  ),
  http.get("http://localhost:3000/api/v1/salary-bands/:category", ({ params }) =>
    HttpResponse.json({
      category: params.category === "1" ? "Administrative" : "Workshop",
      minimumSalary: 1000, growthRate: 0.1, progressionRate: 0.05,
      annualMinimumSalary: 12000, annualGrowthRate: 0.1, annualProgressionRate: 0.05,
      population: 2,
      rows: [{ gradeOrdinal: 1, monthlyMinimum: 1000, monthlyMidpoint: 1100, monthlyMaximum: 1210, annualMinimum: 12000, annualMidpoint: 13200, annualMaximum: 14520 }],
    }),
  ),
  http.get("http://localhost:3000/api/v1/periods/:kind", () =>
    HttpResponse.json([{ id: 1, name: "Nómina sintética 2026", kind: "Payroll", status: "Open", startDate: "2026-12-01", endDate: "2026-12-31" }]),
  ),
  http.get("http://localhost:3000/api/v1/payroll/:periodId", () =>
    HttpResponse.json([{ id: 1, periodId: 1, periodName: "Nómina sintética 2026", jobName: "Analista sintético", departmentName: "Administración sintética", monthlySalary: 1000, annualPackage: 12000, foreignCurrencyMonthly: 0, factor: 1, factorOutOfRange: false, tenureYears: 3 }]),
  ),
  http.get("http://localhost:3000/api/v1/benefits", () =>
    HttpResponse.json([{ id: 1, periodId: 2, periodName: "Beneficios sintéticos", name: "Seguro sintético", amount: 100, headcount: 2, frequency: "Monthly", kind: "Fixed", budget: 3000, total: 2400, difference: 600 }]),
  ),
  http.get("http://localhost:3000/api/v1/performance", () =>
    HttpResponse.json([{ id: 1, periodId: 1, periodName: "Evaluación sintética", status: "Finalized", objectiveScore: 80, competencyScore: 90, salaryBaseSnapshot: 1000, categoryLabel: "Administrativo", finalizedAtUtc: "2026-12-11T00:00:00Z" }]),
  ),
  http.get("http://localhost:3000/api/v1/results/:periodId", () =>
    HttpResponse.json({
      periodId: 1, periodName: "Nómina sintética 2026", sales: 100000, budget: 50000, totalCost: 12000,
      salesDifference: "88000", salesRatio: "8.33", budgetDifference: "38000",
      rows: [{ jobRoleId: 10, jobName: "Analista sintético", departmentName: "Administración sintética", annualCost: 12000, grade: "G5", rangeBucket: "G5", bandMidpoint: 13200, bandMaximum: 14520, absoluteDifference: -1200, compaRatio: 1.1, tenure: "3", salesDifference: "n/d", salesRatio: "n/d", budgetDifference: "38000" }],
    }),
  ),
  http.post("http://localhost:3000/api/v1/auth/sign-out", () => {
    signedIn = false;
    return HttpResponse.json({ csrfToken: "synthetic-csrf-token" });
  }),
];
