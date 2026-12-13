import { http, HttpResponse } from "msw";

/**
 * Synthetic-only API mocks (A-002); no real credentials, tenants or personal data. The tenant
 * identifiers below are invented and are not the reference tenants 83/0/1.
 */
const base = "http://localhost:3000";

type SessionOverrides = {
  isReadOnly?: boolean;
  isReference?: boolean;
  isPlatformAdmin?: boolean;
  permissions?: string[];
};

/**
 * Claim-like permissions of a fully authorized synthetic session. `PlatformManage` is listed for
 * completeness of the client union, but the server authorizes that policy by the `PlatformAdmin`
 * role, so a test that needs a platform write surface sets `isPlatformAdmin` instead.
 */
const ALL_MANAGE_PERMISSIONS = [
  "Benefits.Read",
  "Benefits.Manage",
  "Companies.Read",
  "Companies.Create",
  "Companies.Update",
  "Departments.Read",
  "Departments.Manage",
  "Documents.Read",
  "Documents.Update",
  "Glossary.Read",
  "Glossary.Update",
  "Jobs.Read",
  "Jobs.Manage",
  "Links.Read",
  "Links.Update",
  "Payroll.Read",
  "Payroll.Manage",
  "Performance.Read",
  "Performance.Manage",
  "PlatformManage",
  "Profile.Read",
  "Results.Read",
  "Results.Manage",
  "Roles.Manage",
  "SalaryBands.Read",
  "SalaryBands.Manage",
  "SharedCatalog.Read",
  "Users.Read",
  "Users.Create",
  "Users.Update",
  "Users.Delete",
  "Valuation.Read",
  "Valuation.Manage",
];

/** Synthetic session fixture; exported so tests can re-answer `/session` after a refresh. */
export function syntheticSession(overrides: SessionOverrides = {}) {
  return {
    identity: { userId: 1, displayName: "Usuario sintético", roles: ["TenantAdmin"] },
    tenant: {
      tenantId: 1000,
      kind: overrides.isReference ? "ReferenceTest" : "Customer",
      // `PlatformManage` is role-based on the server and never a permission claim, so the mocked
      // session exposes it the same way: through `isPlatformAdmin`.
      isPlatformAdmin: overrides.isPlatformAdmin ?? false,
      isReference: overrides.isReference ?? false,
      isReadOnly: overrides.isReadOnly ?? overrides.isReference ?? false,
    },
    permissions: overrides.permissions ?? ALL_MANAGE_PERMISSIONS,
    csrfToken: "synthetic-csrf-token",
  };
}

let signedIn = false;
let sessionOverrides: SessionOverrides = {};

export function resetSyntheticSession(): void {
  signedIn = false;
  sessionOverrides = {};
}

export function setSyntheticSignedIn(value: boolean): void {
  signedIn = value;
}

/** Read-only / reference tenant or a reduced permission set, for the disabled-state tests. */
export function setSyntheticSessionOverrides(overrides: SessionOverrides): void {
  sessionOverrides = overrides;
}

function requireCsrf(request: Request): Response | null {
  return request.headers.get("x-csrf-token") === "synthetic-csrf-token"
    ? null
    : HttpResponse.json({ title: "CSRF", status: 400, detail: "Token ausente." }, { status: 400 });
}

/** Sanitized problem with a `code` extension, as the R-ACC/R-83 commands answer it. */
function problem(status: number, code: string, title = "Solicitud no válida"): Response {
  return HttpResponse.json({ title, status, code }, { status });
}

/** Synthetic self-profile of the signed-in session (A-002: invented values, no real person). */
const syntheticProfile = {
  userId: 1,
  email: "usuario@example.invalid",
  role: "TenantAdmin",
  status: "Active",
  isTrial: false,
  trialEndsAtUtc: null,
  tenantId: 1000,
  tenantKind: "Customer",
};

/** Synthetic shared reference catalogs of tenant 83 (R-83); one row of each catalog type. */
const referenceCatalogItems = [
  {
    id: 100,
    catalogType: "Competency",
    name: "Competencia sintética",
    isShared: true,
    isActive: true,
  },
  { id: 101, catalogType: "Sector", name: "Sector sintético", isShared: true, isActive: true },
  {
    id: 201,
    catalogType: "Sector",
    name: "Sector inactivo sintético",
    isShared: true,
    isActive: false,
  },
  {
    id: 102,
    catalogType: "ProductService",
    name: "Producto sintético",
    isShared: true,
    isActive: true,
  },
  { id: 103, catalogType: "Glossary", name: "Glosario sintético", isShared: false, isActive: true },
];

/** `UserRole` is numeric on the wire; `ApiUserView` reports the role name. */
const USER_ROLE_NAMES: Record<string, string> = {
  "1": "Trial",
  "2": "Customer",
  "3": "PlatformAdmin",
  "4": "TenantAdmin",
};

/** Keyed by the numeric `kind` route value the client sends (1 payroll, 2 benefit, 3 evaluation). */
const periodsByKind: Record<string, unknown[]> = {
  "1": [
    {
      id: 1,
      name: "Nómina sintética 2026",
      kind: "Payroll",
      status: "Open",
      startDate: "2026-12-01",
      endDate: "2026-12-31",
    },
  ],
  "2": [
    {
      id: 2,
      name: "Beneficios sintéticos 2026",
      kind: "Benefit",
      status: "Open",
      startDate: "2026-01-01",
      endDate: "2026-12-31",
    },
  ],
  "3": [
    {
      id: 3,
      name: "Evaluación sintética 2026",
      kind: "Evaluation",
      status: "Open",
      startDate: "2026-01-01",
      endDate: "2026-12-31",
    },
  ],
};

/**
 * Synthetic staged-import reports (A-002). The numbers are invented constants: every screen test
 * proves they are rendered as sent, never derived or recounted in the browser.
 */
const slice2ImportReport = {
  kind: "Slice2",
  batchId: "11111111-1111-4111-8111-111111111111",
  inputSha256: "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef",
  inputRows: 12,
  acceptedRows: 10,
  quarantinedRows: 2,
  byEntity: [
    { entityType: "Department", accepted: 4, quarantined: 1 },
    { entityType: "Job", accepted: 6, quarantined: 1 },
  ],
  byReason: [{ reason: "Sector desconocido", count: 2 }],
  wasIdempotentReplay: false,
  completedAtUtc: "2026-12-12T00:00:00Z",
};

const benefitsImportReport = {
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
};

const performanceDetail = {
  id: 1,
  periodId: 3,
  periodName: "Evaluación sintética 2026",
  payrollEntryId: 1,
  status: "Draft",
  objectiveScore: null,
  competencyScore: null,
  salaryBaseSnapshot: 1000,
  categoryLabel: "Administrativo",
  finalizedAtUtc: null,
  objectives: [
    {
      id: 20,
      name: "Objetivo sintético",
      weight: 200,
      tasks: [
        {
          id: 30,
          objectiveId: 20,
          description: "Tarea sintética",
          quality: null,
          startDate: null,
          dueDate: null,
          achievedPercent: null,
          evaluatedOpinion: null,
          supervisorOpinion: null,
          improvementPlan: null,
          revisions: [],
        },
      ],
    },
  ],
  competencies: [{ id: 40, name: "Competencia sintética", weight: 200, rango: null }],
};

export const handlers = [
  http.get(`${base}/api/v1/auth/csrf`, () => HttpResponse.json({ token: "synthetic-csrf-token" })),
  http.get(`${base}/api/v1/session`, () =>
    signedIn
      ? HttpResponse.json(syntheticSession(sessionOverrides))
      : HttpResponse.json(
          { title: "No autenticado", status: 401, detail: "Sesión no iniciada." },
          { status: 401 },
        ),
  ),
  http.post(`${base}/api/v1/auth/sign-in`, async ({ request }) => {
    if (request.headers.get("x-csrf-token") !== "synthetic-csrf-token") {
      return HttpResponse.json({ title: "CSRF", status: 400 }, { status: 400 });
    }
    const body = (await request.json()) as { email?: string; password?: string };
    if (body.email === "test@example.invalid" && body.password === "Synthetic-Pass-123!") {
      signedIn = true;
      return HttpResponse.json(syntheticSession(sessionOverrides));
    }
    return HttpResponse.json(
      { title: "No se pudo iniciar sesión", status: 401, detail: "Credenciales inválidas." },
      { status: 401 },
    );
  }),
  http.post(`${base}/api/v1/auth/sign-out`, () => {
    signedIn = false;
    return HttpResponse.json({ csrfToken: "synthetic-csrf-token" });
  }),
  http.post(`${base}/api/v1/auth/register`, async ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    const body = (await request.json()) as { email?: string; password?: string };
    const email = body.email ?? "";
    if (!email.includes("@")) return problem(400, "invalid_email", "Correo no válido");
    if (email === "duplicado@example.invalid") {
      return problem(400, "duplicate_email", "Correo ya registrado");
    }
    if ((body.password ?? "").length < 12) {
      return problem(400, "weak_password", "Contraseña no válida");
    }
    signedIn = true;
    // A trial registration issues a session with the same shape as sign-in (201 Created).
    return HttpResponse.json(syntheticSession(sessionOverrides), { status: 201 });
  }),

  // ------------------------------------------------------------ R-ACC account (synthetic)
  // The mock echoes the accepted email so the screen can prove it renders the profile the server
  // returned; it never stores credentials nor compares real passwords.
  http.get(`${base}/api/v1/account/profile`, () =>
    signedIn
      ? HttpResponse.json(syntheticProfile)
      : problem(401, "account_not_found", "Cuenta no disponible"),
  ),
  http.put(`${base}/api/v1/account/email`, async ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    const body = (await request.json()) as { currentPassword?: string; email?: string };
    if (body.currentPassword !== "Synthetic-Pass-123!") {
      return problem(400, "invalid_current_password", "Contraseña actual incorrecta");
    }
    const email = body.email ?? "";
    if (!email.includes("@")) return problem(400, "invalid_email", "Correo no válido");
    if (email === "duplicado@example.invalid") {
      return problem(400, "duplicate_email", "Correo ya registrado");
    }
    return HttpResponse.json({
      profile: { ...syntheticProfile, email },
      csrfToken: "synthetic-csrf-token",
    });
  }),
  http.post(`${base}/api/v1/account/password`, async ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    const body = (await request.json()) as {
      currentPassword?: string;
      newPassword?: string;
    };
    if (body.currentPassword !== "Synthetic-Pass-123!") {
      return problem(400, "invalid_current_password", "Contraseña actual incorrecta");
    }
    if ((body.newPassword ?? "").length < 12) {
      return problem(400, "weak_password", "Contraseña nueva no válida");
    }
    if (body.newPassword === body.currentPassword) {
      return problem(400, "same_password", "Contraseña sin cambios");
    }
    return HttpResponse.json({ profile: syntheticProfile, csrfToken: "synthetic-csrf-token" });
  }),

  // ------------------------------------------------------------ R-83 reference data (synthetic)
  // Stateless on purpose: the tests that prove the screen reloads after a mutation override the
  // matching handlers with their own stateful fixtures. The `type` query is honoured, although the
  // screen reads the unfiltered list to derive the type options from the server.
  http.get(`${base}/api/v1/reference-data/types`, () =>
    // The create form is fed from this read, so it works even when the catalog list is empty.
    HttpResponse.json({ items: ["Competency", "Sector", "ProductService", "Glossary"] }),
  ),
  http.get(`${base}/api/v1/reference-data`, ({ request }) => {
    const type = new URL(request.url).searchParams.get("type");
    const items =
      type === null
        ? referenceCatalogItems
        : referenceCatalogItems.filter((item) => item.catalogType === type);
    return HttpResponse.json({ items });
  }),
  http.post(`${base}/api/v1/reference-data`, async ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    const body = (await request.json()) as {
      catalogType?: string;
      name?: string;
      isShared?: boolean;
    };
    return HttpResponse.json(
      {
        id: 500,
        catalogType: body.catalogType ?? "Sector",
        name: body.name ?? "Registro creado",
        isShared: body.isShared ?? false,
        isActive: true,
      },
      { status: 201 },
    );
  }),
  http.patch(`${base}/api/v1/reference-data/:itemId`, async ({ request, params }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    const body = (await request.json()) as { name?: string };
    const item = referenceCatalogItems.find((row) => String(row.id) === String(params.itemId));
    if (!item) return problem(404, "reference_catalog_not_found", "Registro no encontrado");
    return HttpResponse.json({ ...item, name: body.name ?? item.name });
  }),
  http.post(`${base}/api/v1/reference-data/:itemId/activate`, ({ request, params }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    const item = referenceCatalogItems.find((row) => String(row.id) === String(params.itemId));
    if (!item) return problem(404, "reference_catalog_not_found", "Registro no encontrado");
    return HttpResponse.json({ ...item, isActive: true });
  }),
  http.post(`${base}/api/v1/reference-data/:itemId/deactivate`, ({ request, params }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    const item = referenceCatalogItems.find((row) => String(row.id) === String(params.itemId));
    if (!item) return problem(404, "reference_catalog_not_found", "Registro no encontrado");
    return HttpResponse.json({ ...item, isActive: false });
  }),

  // ------------------------------------------------------------ reads
  http.get(`${base}/api/v1/organization`, () =>
    HttpResponse.json([
      {
        id: 1,
        name: "Administración sintética",
        category: "Administrative",
        isActive: true,
        jobs: [
          {
            id: 10,
            name: "Analista sintético",
            parentJobId: null,
            parentName: null,
            score: 500,
            grade: "G5",
            isActive: true,
          },
        ],
      },
    ]),
  ),
  http.get(`${base}/api/v1/valuations`, () =>
    HttpResponse.json([
      {
        jobRoleId: 10,
        valuationId: 200,
        jobName: "Analista sintético",
        departmentName: "Administración sintética",
        category: "Administrative",
        score: 500,
        grade: "G5",
        hasValuation: true,
        provenance: "Detailed",
        gradeStatus: "Derived",
        isStale: false,
        evaluatedAtUtc: "2026-12-11T00:00:00Z",
      },
    ]),
  ),
  http.get(`${base}/api/v1/valuations/factors/:category`, () =>
    HttpResponse.json(["educacion", "experiencia", "problemas"]),
  ),
  http.get(`${base}/api/v1/salary-bands/:category`, ({ params }) =>
    HttpResponse.json({
      category: params.category === "1" ? "Administrative" : "Workshop",
      minimumSalary: 1000,
      growthRate: 0.1,
      progressionRate: 0.05,
      annualMinimumSalary: 12000,
      annualGrowthRate: 0.1,
      annualProgressionRate: 0.05,
      population: 2,
      rows: [
        {
          gradeOrdinal: 1,
          monthlyMinimum: 1000,
          monthlyMidpoint: 1100,
          monthlyMaximum: 1210,
          annualMinimum: 12000,
          annualMidpoint: 13200,
          annualMaximum: 14520,
        },
      ],
    }),
  ),
  http.get(`${base}/api/v1/periods/:kind`, ({ params }) =>
    HttpResponse.json(periodsByKind[String(params.kind)] ?? []),
  ),
  http.get(`${base}/api/v1/payroll/:periodId`, () =>
    HttpResponse.json([
      {
        id: 1,
        periodId: 1,
        periodName: "Nómina sintética 2026",
        jobName: "Analista sintético",
        departmentName: "Administración sintética",
        baseSalary: 900,
        monthlySalary: 1000,
        annualPackage: 12000,
        foreignCurrencyMonthly: 0,
        factor: 1,
        factorOutOfRange: false,
        tenureYears: 3,
        isActive: true,
      },
    ]),
  ),
  http.get(`${base}/api/v1/benefits`, () =>
    HttpResponse.json([
      {
        id: 1,
        periodId: 2,
        periodName: "Beneficios sintéticos",
        name: "Seguro sintético",
        amount: 100,
        headcount: 2,
        frequency: "Monthly",
        kind: "Fixed",
        budget: 3000,
        total: 2400,
        difference: 600,
        levels: [],
      },
    ]),
  ),
  http.get(`${base}/api/v1/benefit-levels`, () =>
    HttpResponse.json([
      { id: 1, name: "Operativo", order: 1, isActive: true },
      { id: 2, name: "Directivo", order: 2, isActive: true },
    ]),
  ),
  http.get(`${base}/api/v1/performance`, () =>
    HttpResponse.json([
      {
        id: 1,
        periodId: 3,
        periodName: "Evaluación sintética 2026",
        status: "Draft",
        objectiveScore: null,
        competencyScore: null,
        salaryBaseSnapshot: 1000,
        categoryLabel: "Administrativo",
        finalizedAtUtc: null,
      },
    ]),
  ),
  http.get(`${base}/api/v1/performance/:evaluationId`, () => HttpResponse.json(performanceDetail)),
  http.get(`${base}/api/v1/results/:periodId`, () =>
    HttpResponse.json({
      periodId: 1,
      periodName: "Nómina sintética 2026",
      sales: 100000,
      budget: 50000,
      totalCost: 12000,
      salesDifference: "88000",
      salesRatio: "8.33",
      budgetDifference: "38000",
      rows: [
        {
          jobRoleId: 10,
          jobName: "Analista sintético",
          departmentName: "Administración sintética",
          annualCost: 12000,
          grade: "G5",
          rangeBucket: "G5",
          bandMidpoint: 13200,
          bandMaximum: 14520,
          absoluteDifference: -1200,
          compaRatio: 1.1,
          tenure: "3",
          salesDifference: "n/d",
          salesRatio: "n/d",
          budgetDifference: "38000",
        },
      ],
    }),
  ),

  http.get(`${base}/api/v1/indicators/:periodId`, ({ params }) =>
    HttpResponse.json({
      periodId: Number(params.periodId),
      periodName: "Nómina sintética 2026",
      currency: "VEF",
      asOfDate: "2026-12-31",
      notes: ["Los montos locales están en VEF; la divisa mensual se excluye y no se convierte."],
      items: [
        {
          code: "headcount",
          label: "Dotación",
          unit: "cargos",
          value: "1",
          nullReason: null,
          definition: "Número de filas de nómina del periodo.",
          nullPolicy: "No aplica: 0 cuando el periodo no tiene filas.",
          rounding: "Entero, sin redondeo.",
        },
        {
          code: "monthly_salary_sum",
          label: "Suma de salario mensual",
          unit: "VEF",
          value: "1000.00",
          nullReason: null,
          definition: "Suma del salario mensual.",
          nullPolicy: "No aplica: 0 cuando no hay filas.",
          rounding: "Mitad hacia arriba, 2 decimales.",
        },
        {
          code: "monthly_salary_average",
          label: "Salario mensual promedio",
          unit: "VEF",
          value: "1000.00",
          nullReason: null,
          definition: "Suma del salario mensual / dotación.",
          nullPolicy: "n/d con no_jobs cuando la dotación es 0.",
          rounding: "Mitad hacia arriba, 2 decimales.",
        },
        {
          code: "monthly_salary_min",
          label: "Salario mensual mínimo",
          unit: "VEF",
          value: "1000.00",
          nullReason: null,
          definition: "Mínimo del salario mensual.",
          nullPolicy: "n/d con no_jobs cuando la dotación es 0.",
          rounding: "Mitad hacia arriba, 2 decimales.",
        },
        {
          code: "monthly_salary_max",
          label: "Salario mensual máximo",
          unit: "VEF",
          value: "1000.00",
          nullReason: null,
          definition: "Máximo del salario mensual.",
          nullPolicy: "n/d con no_jobs cuando la dotación es 0.",
          rounding: "Mitad hacia arriba, 2 decimales.",
        },
        {
          code: "annual_cost_total",
          label: "Costo anual total",
          unit: "VEF",
          value: "15000.00",
          nullReason: null,
          definition: "Suma del paquete anual.",
          nullPolicy: "No aplica: 0 cuando no hay filas.",
          rounding: "Mitad hacia arriba, 2 decimales.",
        },
        {
          code: "compa_ratio_average",
          label: "Compa-ratio promedio",
          unit: "ratio",
          value: null,
          nullReason: "no_comparable_rows",
          definition: "Media de compa-ratio con banda disponible.",
          nullPolicy: "n/d con no_comparable_rows.",
          rounding: "Mitad hacia arriba, 4 decimales.",
        },
        {
          code: "tenure_average_years",
          label: "Antigüedad promedio",
          unit: "años",
          value: "4.00",
          nullReason: null,
          definition: "Media de años completos capturados.",
          nullPolicy: "n/d con no_tenure_captured.",
          rounding: "Mitad hacia arriba, 2 decimales.",
        },
      ],
    }),
  ),

  http.get(`${base}/api/v1/quartiles/:periodId`, ({ params }) =>
    HttpResponse.json({
      periodId: Number(params.periodId),
      periodName: "Nómina sintética 2026",
      currency: "VEF",
      asOfDate: "2026-12-31",
      departmentId: null,
      departmentName: null,
      maxAnnualPackage: "4000.00",
      jobCount: 4,
      classifiedCount: 4,
      nullReason: null,
      disclaimer:
        "Los cuartiles son fracciones del paquete anual máximo del alcance consultado; no son una medida estadística de posición.",
      notes: ["El máximo se calcula dentro del alcance consultado."],
      buckets: [
        {
          code: "quartile_1",
          label: "Cuartil 1",
          rangeLabel: "0 % a menos de 25 % del máximo",
          ordinal: 1,
          count: 1,
          percentageOfJobs: "25.00",
        },
        {
          code: "quartile_2",
          label: "Cuartil 2",
          rangeLabel: "25 % a menos de 50 % del máximo",
          ordinal: 2,
          count: 1,
          percentageOfJobs: "25.00",
        },
        {
          code: "quartile_3",
          label: "Cuartil 3",
          rangeLabel: "50 % a menos de 75 % del máximo",
          ordinal: 3,
          count: 1,
          percentageOfJobs: "25.00",
        },
        {
          code: "quartile_4",
          label: "Cuartil 4",
          rangeLabel: "75 % a 100 % del máximo (incluye el máximo)",
          ordinal: 4,
          count: 1,
          percentageOfJobs: "25.00",
        },
      ],
      jobs: [
        {
          jobRoleId: 10,
          jobName: "Cargo sintético 1",
          departmentName: "Administración sintética",
          annualPackage: "500.00",
          percentOfMax: "12.50",
          bucketCode: "quartile_1",
          bucketLabel: "Cuartil 1",
          nullReason: null,
        },
        {
          jobRoleId: 11,
          jobName: "Cargo sintético 2",
          departmentName: "Administración sintética",
          annualPackage: "1500.00",
          percentOfMax: "37.50",
          bucketCode: "quartile_2",
          bucketLabel: "Cuartil 2",
          nullReason: null,
        },
        {
          jobRoleId: 12,
          jobName: "Cargo sintético 3",
          departmentName: "Administración sintética",
          annualPackage: "2500.00",
          percentOfMax: "62.50",
          bucketCode: "quartile_3",
          bucketLabel: "Cuartil 3",
          nullReason: null,
        },
        {
          jobRoleId: 13,
          jobName: "Cargo sintético 4",
          departmentName: "Administración sintética",
          annualPackage: "4000.00",
          percentOfMax: "100.00",
          bucketCode: "quartile_4",
          bucketLabel: "Cuartil 4",
          nullReason: null,
        },
      ],
    }),
  ),

  // ------------------------------------------------------------ F5 workspace reads
  http.get(`${base}/api/v1/company`, () =>
    HttpResponse.json({
      companyId: 500,
      name: "Empresa sintética",
      sectors: ["Sector sintético"],
      productServices: ["Producto sintético"],
      scales: [
        { category: "Administrative", bandCount: 3, fromPoints: 0, toPoints: 300 },
        { category: "Plant", bandCount: 2, fromPoints: 0, toPoints: 200 },
      ],
    }),
  ),
  http.get(`${base}/api/v1/users`, () =>
    HttpResponse.json([
      {
        id: 1,
        email: "usuario@example.invalid",
        role: "TenantAdmin",
        status: "Active",
        isTrial: false,
        trialEndsAtUtc: null,
      },
      {
        id: 2,
        email: "prueba@example.invalid",
        role: "Trial",
        status: "Active",
        isTrial: true,
        trialEndsAtUtc: "2027-01-11T00:00:00Z",
      },
    ]),
  ),
  http.get(`${base}/api/v1/catalogs/shared`, () =>
    HttpResponse.json([
      { id: 100, catalogType: "Competency", name: "Competencia sintética" },
      { id: 101, catalogType: "Sector", name: "Sector sintético" },
      { id: 102, catalogType: "ProductService", name: "Producto sintético" },
      { id: 103, catalogType: "Glossary", name: "Glosario sintético" },
    ]),
  ),
  http.get(`${base}/api/v1/catalogs/documents`, () =>
    HttpResponse.json([
      {
        id: 200,
        originalName: "documento-sintetico.pdf",
        contentType: "application/pdf",
        sizeBytes: 2048,
        uploadedAtUtc: "2026-12-12T00:00:00Z",
        isActive: true,
      },
    ]),
  ),
  http.get(`${base}/api/v1/catalogs/links`, () =>
    HttpResponse.json([
      {
        id: 300,
        title: "Enlace sintético",
        url: "https://example.invalid/recurso",
        isActive: true,
        updatedAt: "2026-12-12T00:00:00Z",
      },
    ]),
  ),
  http.get(`${base}/api/v1/catalogs/glossary`, () =>
    HttpResponse.json([
      {
        id: 400,
        term: "Término sintético",
        definition: "Definición sintética.",
        isActive: true,
        updatedAt: "2026-12-12T00:00:00Z",
      },
    ]),
  ),

  // ------------------------------------------------------------ mutations (synthetic)
  http.post(`${base}/api/v1/departments`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      id: 2,
      name: "Departamento creado",
      category: "Administrative",
      isActive: true,
    });
  }),
  http.patch(`${base}/api/v1/departments/:departmentId`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      id: 1,
      name: "Departamento renombrado",
      category: "Administrative",
      isActive: true,
    });
  }),
  http.post(`${base}/api/v1/departments/:departmentId/deactivate`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      id: 1,
      name: "Administración sintética",
      category: "Administrative",
      isActive: false,
    });
  }),
  http.post(`${base}/api/v1/jobs`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      id: 12,
      departmentId: 1,
      departmentName: "Administración sintética",
      name: "Cargo creado",
      category: "Administrative",
      score: 500,
      grade: "G5",
      isActive: true,
    });
  }),
  http.patch(`${base}/api/v1/jobs/:jobId`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      id: 10,
      departmentId: 1,
      departmentName: "Administración sintética",
      name: "Analista sintético",
      category: "Administrative",
      score: 520,
      grade: "G5",
      isActive: true,
    });
  }),
  http.post(`${base}/api/v1/jobs/:jobId/deactivate`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      id: 10,
      departmentId: 1,
      departmentName: "Administración sintética",
      name: "Analista sintético",
      category: "Administrative",
      score: 500,
      grade: "G5",
      isActive: false,
    });
  }),
  http.put(`${base}/api/v1/jobs/:jobId/description/:section`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({ jobId: 10, status: "Draft", itemCount: 1 });
  }),
  http.post(`${base}/api/v1/jobs/:jobId/description/complete`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({ jobId: 10, status: "Complete", itemCount: 1 });
  }),
  http.post(`${base}/api/v1/jobs/:jobId/description/draft`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({ jobId: 10, status: "Draft", itemCount: 1 });
  }),
  http.put(`${base}/api/v1/jobs/:jobId/parent`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({ jobId: 10, parentJobId: null, parentName: null });
  }),
  http.post(`${base}/api/v1/valuations/:jobRoleId/direct`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      valuationId: 202,
      jobRoleId: 10,
      score: 500,
      grade: "G5",
      provenance: "Direct",
      gradeStatus: "Derived",
      isStale: false,
    });
  }),
  http.post(`${base}/api/v1/valuations/:jobRoleId/detailed`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      valuationId: 203,
      jobRoleId: 10,
      score: 500,
      grade: "G5",
      provenance: "Detailed",
      gradeStatus: "Derived",
      isStale: false,
    });
  }),
  http.post(`${base}/api/v1/valuations/:valuationId/recalculate`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      valuationId: 201,
      jobRoleId: 11,
      score: 400,
      grade: "G4",
      provenance: "Detailed",
      gradeStatus: "Derived",
      isStale: false,
    });
  }),
  http.post(`${base}/api/v1/periods`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      id: 4,
      name: "Periodo creado",
      kind: "Payroll",
      status: "Open",
      startDate: "2027-01-01",
      endDate: "2027-01-31",
    });
  }),
  http.post(`${base}/api/v1/periods/:periodId/close`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      id: 1,
      name: "Nómina sintética 2026",
      kind: "Payroll",
      status: "Closed",
      startDate: "2026-12-01",
      endDate: "2026-12-31",
    });
  }),
  http.post(`${base}/api/v1/payroll`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      id: 2,
      periodId: 1,
      periodName: "Nómina sintética 2026",
      jobName: "Analista sintético",
      departmentName: "Administración sintética",
      baseSalary: 1000,
      monthlySalary: 1200,
      annualPackage: 14400,
      foreignCurrencyMonthly: 0,
      factor: 12,
      factorOutOfRange: false,
      tenureYears: 3,
      isActive: true,
    });
  }),
  http.put(`${base}/api/v1/payroll/:entryId`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      id: 1,
      periodId: 1,
      periodName: "Nómina sintética 2026",
      jobName: "Analista sintético",
      departmentName: "Administración sintética",
      baseSalary: 1100,
      monthlySalary: 1300,
      annualPackage: 15600,
      foreignCurrencyMonthly: 0,
      factor: 12,
      factorOutOfRange: false,
      tenureYears: 3,
      isActive: true,
    });
  }),
  http.post(`${base}/api/v1/payroll/:entryId/deactivate`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      id: 1,
      periodId: 1,
      periodName: "Nómina sintética 2026",
      jobName: "Analista sintético",
      departmentName: "Administración sintética",
      baseSalary: 900,
      monthlySalary: 1000,
      annualPackage: 12000,
      foreignCurrencyMonthly: 0,
      factor: 1,
      factorOutOfRange: false,
      tenureYears: 3,
      isActive: false,
    });
  }),
  http.post(`${base}/api/v1/payroll/:entryId/reactivate`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      id: 1,
      periodId: 1,
      periodName: "Nómina sintética 2026",
      jobName: "Analista sintético",
      departmentName: "Administración sintética",
      baseSalary: 900,
      monthlySalary: 1000,
      annualPackage: 12000,
      foreignCurrencyMonthly: 0,
      factor: 1,
      factorOutOfRange: false,
      tenureYears: 3,
      isActive: true,
    });
  }),
  http.post(`${base}/api/v1/benefits`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      id: 2,
      periodId: 2,
      periodName: "Beneficios sintéticos",
      name: "Beneficio creado",
      amount: 100,
      headcount: 2,
      frequency: "Monthly",
      kind: "Fixed",
      budget: 3000,
      total: 2400,
      difference: 600,
      levels: [],
    });
  }),
  http.put(`${base}/api/v1/benefits/:benefitId`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      id: 1,
      periodId: 2,
      periodName: "Beneficios sintéticos",
      name: "Seguro sintético",
      amount: 150,
      headcount: 2,
      frequency: "Monthly",
      kind: "Fixed",
      budget: 3000,
      total: 3600,
      difference: -600,
      levels: [],
    });
  }),
  http.put(`${base}/api/v1/benefits/:benefitId/levels`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      id: 1,
      periodId: 2,
      periodName: "Beneficios sintéticos",
      name: "Seguro sintético",
      amount: 100,
      headcount: 2,
      frequency: "Monthly",
      kind: "Fixed",
      budget: 3000,
      total: 2400,
      difference: 600,
      levels: [{ id: 1, name: "Operativo", order: 1, isActive: true }],
    });
  }),
  http.post(`${base}/api/v1/benefit-levels`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({ id: 3, name: "Nivel creado", order: 3, isActive: true });
  }),
  http.put(`${base}/api/v1/benefit-levels/:levelId`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({ id: 1, name: "Operativo actualizado", order: 1, isActive: true });
  }),
  http.post(`${base}/api/v1/benefit-levels/:levelId/deactivate`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({ id: 1, name: "Operativo", order: 1, isActive: false });
  }),
  http.post(`${base}/api/v1/benefit-levels/:levelId/reactivate`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({ id: 1, name: "Operativo", order: 1, isActive: true });
  }),
  http.post(`${base}/api/v1/performance`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      id: 5,
      periodId: 3,
      periodName: "Evaluación sintética 2026",
      status: "Draft",
      objectiveScore: null,
      competencyScore: null,
      salaryBaseSnapshot: 1000,
      categoryLabel: "Administrativo",
      finalizedAtUtc: null,
    });
  }),
  http.post(`${base}/api/v1/performance/:evaluationId/tasks/:taskId/rating`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      id: 1,
      periodId: 3,
      periodName: "Evaluación sintética 2026",
      status: "Draft",
      objectiveScore: null,
      competencyScore: null,
      salaryBaseSnapshot: 1000,
      categoryLabel: "Administrativo",
      finalizedAtUtc: null,
    });
  }),
  http.post(
    `${base}/api/v1/performance/:evaluationId/competencies/:competencyId/rating`,
    ({ request }) => {
      const csrf = requireCsrf(request);
      if (csrf) return csrf;
      return HttpResponse.json({
        id: 1,
        periodId: 3,
        periodName: "Evaluación sintética 2026",
        status: "Draft",
        objectiveScore: null,
        competencyScore: null,
        salaryBaseSnapshot: 1000,
        categoryLabel: "Administrativo",
        finalizedAtUtc: null,
      });
    },
  ),
  http.post(`${base}/api/v1/performance/:evaluationId/finalize`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      id: 1,
      periodId: 3,
      periodName: "Evaluación sintética 2026",
      status: "Finalized",
      objectiveScore: 800,
      competencyScore: 900,
      salaryBaseSnapshot: 1000,
      categoryLabel: "Administrativo",
      finalizedAtUtc: "2026-12-12T00:00:00Z",
    });
  }),

  // ------------------------------------------------------------ F5 mutations (synthetic)
  http.post(`${base}/api/v1/salary-bands/:category`, async ({ request, params }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    const body = (await request.json()) as {
      minimumSalary?: number | string;
      growthRate?: number | string;
      progressionRate?: number | string;
    };
    // The mock echoes the configured parameters so the screen can prove it renders server data.
    return HttpResponse.json({
      category: params.category === "1" ? "Administrative" : "Workshop",
      minimumSalary: body.minimumSalary ?? 1000,
      growthRate: body.growthRate ?? 0.5,
      progressionRate: body.progressionRate ?? 0.9,
      annualMinimumSalary: 12000,
      annualGrowthRate: 0.5,
      annualProgressionRate: 0.9,
      population: 2,
      rows: [
        {
          gradeOrdinal: 1,
          monthlyMinimum: 1000,
          monthlyMidpoint: 1500,
          monthlyMaximum: 2850,
          annualMinimum: 12000,
          annualMidpoint: 18000,
          annualMaximum: 34200,
        },
      ],
    });
  }),
  http.post(`${base}/api/v1/results/:periodId/inputs`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      periodId: 1,
      periodName: "Nómina sintética 2026",
      sales: 120000,
      budget: 60000,
      totalCost: 12000,
      salesDifference: "108000",
      salesRatio: "9.00",
      budgetDifference: "48000",
      rows: [
        {
          jobRoleId: 10,
          jobName: "Analista sintético",
          departmentName: "Administración sintética",
          annualCost: 12000,
          grade: "G5",
          rangeBucket: "G5",
          bandMidpoint: 13200,
          bandMaximum: 14520,
          absoluteDifference: -1200,
          compaRatio: 1.1,
          tenure: "3",
          salesDifference: "n/d",
          salesRatio: "n/d",
          budgetDifference: "48000",
        },
      ],
    });
  }),

  // ------------------------------------------------------------ F6 workspace mutations (synthetic)
  http.put(`${base}/api/v1/company/name`, async ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    const body = (await request.json()) as { name?: string };
    // The mock echoes the accepted name so the screen can prove it renders server data.
    return HttpResponse.json({
      companyId: 500,
      name: body.name ?? "Empresa sintética",
      sectors: ["Sector sintético"],
      productServices: ["Producto sintético"],
      scales: [
        { category: "Administrative", bandCount: 3, fromPoints: 0, toPoints: 300 },
        { category: "Plant", bandCount: 2, fromPoints: 0, toPoints: 200 },
      ],
    });
  }),
  http.put(`${base}/api/v1/company/scales/:category`, async ({ request, params }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    const body = (await request.json()) as {
      bands?: { fromPoints?: number | string; toPoints?: number | string }[];
    };
    const bands = body.bands ?? [];
    const scale = {
      category: params.category === "2" ? "Plant" : "Administrative",
      bandCount: bands.length,
      fromPoints: bands[0]?.fromPoints ?? 0,
      toPoints: bands[bands.length - 1]?.toPoints ?? 0,
    };
    return HttpResponse.json({
      companyId: 500,
      name: "Empresa sintética",
      sectors: ["Sector sintético"],
      productServices: ["Producto sintético"],
      scales: [scale],
    });
  }),
  http.post(`${base}/api/v1/users`, async ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    const body = (await request.json()) as { email?: string; role?: number };
    return HttpResponse.json({
      id: 3,
      email: body.email ?? "nuevo@example.invalid",
      role: USER_ROLE_NAMES[String(body.role ?? 2)] ?? "Customer",
      status: "Active",
      isTrial: body.role === 1,
      trialEndsAtUtc: null,
    });
  }),
  http.put(`${base}/api/v1/users/:userId`, async ({ request, params }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    const body = (await request.json()) as { email?: string; role?: number; status?: number };
    return HttpResponse.json({
      id: Number(params.userId),
      email: body.email ?? "usuario@example.invalid",
      role: USER_ROLE_NAMES[String(body.role ?? 4)] ?? "TenantAdmin",
      status: body.status === 2 ? "Inactive" : "Active",
      isTrial: false,
      trialEndsAtUtc: null,
    });
  }),
  http.post(`${base}/api/v1/users/:userId/deactivate`, ({ request, params }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json({
      id: Number(params.userId),
      email: "usuario@example.invalid",
      role: "TenantAdmin",
      status: "Inactive",
      isTrial: false,
      trialEndsAtUtc: null,
    });
  }),
  http.post(`${base}/api/v1/catalogs/links`, async ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    const body = (await request.json()) as { title?: string; url?: string };
    return HttpResponse.json({
      id: 301,
      title: body.title ?? "Enlace creado",
      url: body.url ?? "https://example.invalid/nuevo",
      isActive: true,
      updatedAt: "2026-12-12T00:00:00Z",
    });
  }),
  http.put(`${base}/api/v1/catalogs/links/:linkId`, async ({ request, params }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    const body = (await request.json()) as { title?: string; url?: string };
    return HttpResponse.json({
      id: Number(params.linkId),
      title: body.title ?? "Enlace sintético",
      url: body.url ?? "https://example.invalid/recurso",
      isActive: true,
      updatedAt: "2026-12-12T00:00:00Z",
    });
  }),
  http.post(`${base}/api/v1/catalogs/links/:linkId/deactivate`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    // Active-only read model: the command answers 204 with an empty body.
    return new HttpResponse(null, { status: 204 });
  }),
  http.post(`${base}/api/v1/catalogs/glossary`, async ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    const body = (await request.json()) as { term?: string; definition?: string };
    return HttpResponse.json({
      id: 401,
      term: body.term ?? "Término creado",
      definition: body.definition ?? "Definición creada.",
      isActive: true,
      updatedAt: "2026-12-12T00:00:00Z",
    });
  }),
  http.put(`${base}/api/v1/catalogs/glossary/:entryId`, async ({ request, params }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    const body = (await request.json()) as { term?: string; definition?: string };
    return HttpResponse.json({
      id: Number(params.entryId),
      term: body.term ?? "Término sintético",
      definition: body.definition ?? "Definición sintética.",
      isActive: true,
      updatedAt: "2026-12-12T00:00:00Z",
    });
  }),
  http.post(`${base}/api/v1/catalogs/glossary/:entryId/deactivate`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    // Active-only read model: the command answers 204 with an empty body.
    return new HttpResponse(null, { status: 204 });
  }),

  // ------------------------------------------------------------ F7 onboarding, imports and documents
  // The mocks answer every request of an authenticated session and do not evaluate the server's
  // authorization policies: the disabled-state tests drive the session overrides instead.
  http.get(`${base}/api/v1/company/onboarding/options`, () =>
    HttpResponse.json({
      sectors: [
        { id: 100, name: "Sector sintético" },
        { id: 101, name: "Sector secundario sintético" },
      ],
      productServices: [{ id: 102, name: "Producto sintético" }],
    }),
  ),
  http.post(`${base}/api/v1/company/onboarding`, async ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    const body = (await request.json()) as { name?: string };
    // The mock echoes the accepted name so the screen can prove it renders server data.
    return HttpResponse.json({
      companyId: 500,
      name: body.name ?? "Empresa sintética",
      sectors: ["Sector sintético"],
      productServices: ["Producto sintético"],
      scales: [],
    });
  }),
  http.post(`${base}/api/v1/imports/slice2`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    // Multipart upload: the mock never inspects the file the browser sent.
    return HttpResponse.json(slice2ImportReport);
  }),
  http.get(`${base}/api/v1/imports/slice2/:batchId`, () => HttpResponse.json(slice2ImportReport)),
  http.post(`${base}/api/v1/imports/benefits`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    return HttpResponse.json(benefitsImportReport);
  }),
  http.get(`${base}/api/v1/imports/benefits/:batchId`, () =>
    HttpResponse.json(benefitsImportReport),
  ),
  http.post(`${base}/api/v1/catalogs/documents`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    // Multipart upload: the mock answers a synthetic document and never inspects the file.
    return HttpResponse.json({
      id: 201,
      originalName: "documento-nuevo.pdf",
      contentType: "application/pdf",
      sizeBytes: 1024,
      uploadedAtUtc: "2026-12-12T00:00:00Z",
      isActive: true,
    });
  }),
  http.get(
    `${base}/api/v1/catalogs/documents/:documentId/content`,
    () =>
      // Binary stream in production; the synthetic stand-in is plain text.
      new HttpResponse("Contenido sintético.", {
        status: 200,
        headers: { "Content-Type": "text/plain" },
      }),
  ),
  http.post(`${base}/api/v1/catalogs/documents/:documentId/deactivate`, ({ request }) => {
    const csrf = requireCsrf(request);
    if (csrf) return csrf;
    // Active-only read model: the command answers 204 with an empty body.
    return new HttpResponse(null, { status: 204 });
  }),
];
