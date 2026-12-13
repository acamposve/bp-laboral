import { api, setCsrfToken } from "./client";
import { ApiError } from "./session";

import type { CompensationResult, SalaryBand } from "./domain";
import type { components, paths } from "./schema";

export type DepartmentCommand = components["schemas"]["ApiDepartmentCommandView"];
export type JobCommand = components["schemas"]["ApiJobCommandView"];
export type JobDescriptionCommand = components["schemas"]["ApiJobDescriptionCommandView"];
export type JobHierarchyCommand = components["schemas"]["ApiJobHierarchyCommandView"];
export type ValuationCommand = components["schemas"]["ApiValuationCommandView"];
export type PeriodCommand = components["schemas"]["ApiPeriodView"];
export type PayrollCommand = components["schemas"]["ApiPayrollEntryView"];
export type BenefitCommand = components["schemas"]["ApiBenefitRowView"];
export type BenefitLevelCommand = components["schemas"]["ApiBenefitLevelView"];
export type PerformanceCommand = components["schemas"]["ApiPerformanceRowView"];
export type PerformanceDetailCommand = components["schemas"]["ApiPerformanceDetailView"];

export type CreateDepartmentInput = components["schemas"]["ApiCreateDepartmentRequest"];
export type CreateJobInput = components["schemas"]["ApiCreateJobRequest"];
export type UpdateJobInput = components["schemas"]["ApiUpdateJobRequest"];
export type DetailedValuationInput = components["schemas"]["ApiSaveDetailedValuationRequest"];
export type DirectValuationInput = components["schemas"]["ApiSaveDirectValuationRequest"];
export type CreatePeriodInput = components["schemas"]["ApiCreatePeriodRequest"];
export type CreatePayrollInput = components["schemas"]["ApiCreatePayrollEntryRequest"];
export type UpdatePayrollInput = components["schemas"]["ApiUpdatePayrollEntryRequest"];
export type CreateBenefitInput = components["schemas"]["ApiCreateBenefitRequest"];
export type UpdateBenefitInput = components["schemas"]["ApiBenefitRequest"];
export type SaveBenefitLevelInput = components["schemas"]["ApiSaveBenefitLevelRequest"];
export type SetBenefitLevelsInput = components["schemas"]["ApiSetBenefitLevelsRequest"];
export type CreatePerformanceInput = components["schemas"]["ApiCreatePerformanceEvaluationRequest"];
export type SavePerformanceObjectiveInput = components["schemas"]["ApiSaveObjectiveRequest"];
export type AddPerformanceTaskInput = components["schemas"]["ApiAddTaskRequest"];
export type UpdatePerformanceTaskInput = components["schemas"]["ApiUpdateTaskRequest"];
export type SalaryBandParametersInput = components["schemas"]["ApiSaveSalaryBandParametersRequest"];
export type ResultInputsInput = components["schemas"]["ApiSaveResultInputsRequest"];
export type CompanyNameInput = components["schemas"]["ApiUpdateCompanyNameRequest"];
export type CompanyScaleInput = components["schemas"]["ApiReplaceScaleRequest"];
export type SalaryBandInput = components["schemas"]["ApiSalaryBandInput"];
export type CreateUserInput = components["schemas"]["CreateUserRequest"];
export type UpdateUserInput = components["schemas"]["UpdateUserRequest"];
export type InterestLinkInput = components["schemas"]["ApiInterestLinkRequest"];
export type GlossaryEntryInput = components["schemas"]["ApiGlossaryEntryRequest"];
export type OnboardCompanyInput = components["schemas"]["ApiOnboardCompanyRequest"];

export type CompanyCommand = components["schemas"]["ApiCompanyProfileView"];
export type UserCommand = components["schemas"]["ApiUserView"];
export type InterestLinkCommand = components["schemas"]["ApiInterestLinkView"];
export type GlossaryEntryCommand = components["schemas"]["ApiGlossaryEntryView"];
export type DocumentCommand = components["schemas"]["ApiDocumentView"];
export type ImportReportCommand = components["schemas"]["ApiImportReportView"];

export type AccountProfile = components["schemas"]["ApiAccountProfileView"];
export type AccountCredentialChanged = components["schemas"]["ApiAccountCredentialChanged"];
export type AccountEmailInput = components["schemas"]["ApiAccountEmailRequest"];
export type AccountPasswordInput = components["schemas"]["ApiAccountPasswordRequest"];
export type ReferenceCatalogItem = components["schemas"]["ApiReferenceCatalogItemView"];
export type ReferenceCatalogList = components["schemas"]["ApiReferenceCatalogList"];
export type ReferenceCatalogTypes = components["schemas"]["ApiReferenceCatalogTypes"];
export type CreateReferenceCatalogInput = components["schemas"]["ApiReferenceCatalogCreateRequest"];

/**
 * The generated schema describes a multipart upload with the server-side `IFormFile` members
 * (`ContentType`, `FileName`, `Length`, …), because that is how ASP.NET Core documents
 * `[FromForm] IFormFile`. The browser cannot send that shape: it must send a real `FormData` and
 * let the browser set the `Content-Type` with the boundary. Every upload therefore casts at this
 * single boundary; `openapi-fetch` leaves a `FormData` body untouched and omits the
 * `Content-Type` header for it. The response type stays the generated one.
 */
type UploadFormBody<Path extends keyof paths> = paths[Path] extends {
  post: { requestBody: { content: { "application/x-www-form-urlencoded": infer Body } } };
}
  ? Body
  : never;

/**
 * Status-to-message map for authorized mutations. The server returns sanitized
 * `ProblemDetails`; the SPA renders its own Spanish text from the status code so no server
 * detail, SQL or exception text is ever displayed (A-004 rule 3).
 */
export function mutationMessage(status: number): string {
  switch (status) {
    case 400:
      return "Revise los datos enviados: hay valores no válidos.";
    case 401:
      return "La sesión no está iniciada o expiró.";
    case 403:
      return "No tiene permisos para esta operación o el tenant es de solo lectura.";
    case 404:
      return "El registro ya no existe en el tenant activo.";
    case 409:
      return "La operación entra en conflicto con el estado actual del registro.";
    default:
      return "No se pudo completar la operación. Intente nuevamente.";
  }
}

function fail(status: number): ApiError {
  return new ApiError(status, mutationMessage(status));
}

function ensure<T>(data: T | undefined, response: Response): T {
  if (!response.ok || data === undefined) throw fail(response.status);
  return data;
}

/**
 * The R-ACC and R-83 commands answer a sanitized `ProblemDetails` whose `code` extension
 * distinguishes the rejected precondition (wrong current password, weak password, duplicate
 * catalog name, …). The generated schema does not describe that extension, so it is read here at
 * the single response boundary and translated into Spanish; an unknown code falls back to the
 * status-based message and no server detail is ever displayed (A-004 rule 3).
 */
function problemCode(error: unknown): string | null {
  if (typeof error !== "object" || error === null) return null;
  const code = (error as { code?: unknown }).code;
  return typeof code === "string" ? code : null;
}

function ensureWithMessages<T>(
  data: T | undefined,
  response: Response,
  error: unknown,
  messages: Readonly<Record<string, string>>,
): T {
  if (!response.ok || data === undefined) {
    const code = problemCode(error);
    const translated = code === null ? undefined : messages[code];
    throw new ApiError(response.status, translated ?? mutationMessage(response.status));
  }
  return data;
}

// ---------------------------------------------------------------- departments

export async function createDepartment(input: CreateDepartmentInput): Promise<DepartmentCommand> {
  const { data, response } = await api.POST("/api/v1/departments", { body: input });
  return ensure(data, response);
}

export async function renameDepartment(
  departmentId: number,
  name: string,
): Promise<DepartmentCommand> {
  const { data, response } = await api.PATCH("/api/v1/departments/{departmentId}", {
    params: { path: { departmentId } },
    body: { name },
  });
  return ensure(data, response);
}

export async function deactivateDepartment(departmentId: number): Promise<DepartmentCommand> {
  const { data, response } = await api.POST("/api/v1/departments/{departmentId}/deactivate", {
    params: { path: { departmentId } },
  });
  return ensure(data, response);
}

// ---------------------------------------------------------------- jobs

export async function createJob(input: CreateJobInput): Promise<JobCommand> {
  const { data, response } = await api.POST("/api/v1/jobs", { body: input });
  return ensure(data, response);
}

export async function updateJob(jobId: number, input: UpdateJobInput): Promise<JobCommand> {
  const { data, response } = await api.PATCH("/api/v1/jobs/{jobId}", {
    params: { path: { jobId } },
    body: input,
  });
  return ensure(data, response);
}

export async function deactivateJob(jobId: number): Promise<JobCommand> {
  const { data, response } = await api.POST("/api/v1/jobs/{jobId}/deactivate", {
    params: { path: { jobId } },
  });
  return ensure(data, response);
}

/** Ordered plain-text items for one description section; the server replaces them atomically. */
export async function saveDescriptionSection(
  jobId: number,
  section: number,
  texts: string[],
): Promise<JobDescriptionCommand> {
  const { data, response } = await api.PUT("/api/v1/jobs/{jobId}/description/{section}", {
    params: { path: { jobId, section } },
    body: { texts },
  });
  return ensure(data, response);
}

export async function setDescriptionStatus(
  jobId: number,
  status: "complete" | "draft",
): Promise<JobDescriptionCommand> {
  const { data, response } =
    status === "complete"
      ? await api.POST("/api/v1/jobs/{jobId}/description/complete", { params: { path: { jobId } } })
      : await api.POST("/api/v1/jobs/{jobId}/description/draft", { params: { path: { jobId } } });
  return ensure(data, response);
}

export async function assignReportingLine(
  jobId: number,
  parentJobId: number | null,
): Promise<JobHierarchyCommand> {
  const { data, response } = await api.PUT("/api/v1/jobs/{jobId}/parent", {
    params: { path: { jobId } },
    body: { parentJobId },
  });
  return ensure(data, response);
}

// ---------------------------------------------------------------- valuation

export async function saveDetailedValuation(
  jobRoleId: number,
  input: DetailedValuationInput,
): Promise<ValuationCommand> {
  const { data, response } = await api.POST("/api/v1/valuations/{jobRoleId}/detailed", {
    params: { path: { jobRoleId } },
    body: input,
  });
  return ensure(data, response);
}

export async function saveDirectValuation(
  jobRoleId: number,
  input: DirectValuationInput,
): Promise<ValuationCommand> {
  const { data, response } = await api.POST("/api/v1/valuations/{jobRoleId}/direct", {
    params: { path: { jobRoleId } },
    body: input,
  });
  return ensure(data, response);
}

/** D-02/D-03: re-derives a stale grade from the current company/category scale. */
export async function recalculateValuationGrade(valuationId: number): Promise<ValuationCommand> {
  const { data, response } = await api.POST("/api/v1/valuations/{valuationId}/recalculate", {
    params: { path: { valuationId } },
  });
  return ensure(data, response);
}

// ---------------------------------------------------------------- periods and payroll

export async function createPeriod(input: CreatePeriodInput): Promise<PeriodCommand> {
  const { data, response } = await api.POST("/api/v1/periods", { body: input });
  return ensure(data, response);
}

export async function closePeriod(periodId: number): Promise<PeriodCommand> {
  const { data, response } = await api.POST("/api/v1/periods/{periodId}/close", {
    params: { path: { periodId } },
  });
  return ensure(data, response);
}

export async function createPayrollEntry(input: CreatePayrollInput): Promise<PayrollCommand> {
  const { data, response } = await api.POST("/api/v1/payroll", { body: input });
  return ensure(data, response);
}

export async function updatePayrollEntry(
  entryId: number,
  input: UpdatePayrollInput,
): Promise<PayrollCommand> {
  const { data, response } = await api.PUT("/api/v1/payroll/{entryId}", {
    params: { path: { entryId } },
    body: input,
  });
  return ensure(data, response);
}

export async function deactivatePayrollEntry(entryId: number): Promise<PayrollCommand> {
  const { data, response } = await api.POST("/api/v1/payroll/{entryId}/deactivate", {
    params: { path: { entryId } },
  });
  return ensure(data, response);
}

export async function reactivatePayrollEntry(entryId: number): Promise<PayrollCommand> {
  const { data, response } = await api.POST("/api/v1/payroll/{entryId}/reactivate", {
    params: { path: { entryId } },
  });
  return ensure(data, response);
}

// ---------------------------------------------------------------- benefits

export async function createBenefit(input: CreateBenefitInput): Promise<BenefitCommand> {
  const { data, response } = await api.POST("/api/v1/benefits", { body: input });
  return ensure(data, response);
}

export async function updateBenefit(
  benefitId: number,
  input: UpdateBenefitInput,
): Promise<BenefitCommand> {
  const { data, response } = await api.PUT("/api/v1/benefits/{benefitId}", {
    params: { path: { benefitId } },
    body: input,
  });
  return ensure(data, response);
}

// ---------------------------------------------------------------- benefit levels (T4-01/T4-04)

export async function createBenefitLevel(
  input: SaveBenefitLevelInput,
): Promise<BenefitLevelCommand> {
  const { data, response } = await api.POST("/api/v1/benefit-levels", { body: input });
  return ensure(data, response);
}

export async function updateBenefitLevel(
  levelId: number,
  input: SaveBenefitLevelInput,
): Promise<BenefitLevelCommand> {
  const { data, response } = await api.PUT("/api/v1/benefit-levels/{levelId}", {
    params: { path: { levelId } },
    body: input,
  });
  return ensure(data, response);
}

export async function deactivateBenefitLevel(levelId: number): Promise<BenefitLevelCommand> {
  const { data, response } = await api.POST("/api/v1/benefit-levels/{levelId}/deactivate", {
    params: { path: { levelId } },
  });
  return ensure(data, response);
}

export async function reactivateBenefitLevel(levelId: number): Promise<BenefitLevelCommand> {
  const { data, response } = await api.POST("/api/v1/benefit-levels/{levelId}/reactivate", {
    params: { path: { levelId } },
  });
  return ensure(data, response);
}

export async function setBenefitLevels(
  benefitId: number,
  input: SetBenefitLevelsInput,
): Promise<BenefitCommand> {
  const { data, response } = await api.PUT("/api/v1/benefits/{benefitId}/levels", {
    params: { path: { benefitId } },
    body: input,
  });
  return ensure(data, response);
}

// ---------------------------------------------------------------- salary bands and results

/**
 * BAN-4…BAN-7: the six configured rates travel as fractions — the same unit the read projection
 * returns — so a saved band round-trips back into the form without a unit change. Every band,
 * midpoint and maximum is recalculated by the server.
 */
export async function saveSalaryBandParameters(
  category: 1 | 2,
  input: SalaryBandParametersInput,
): Promise<SalaryBand> {
  const { data, response } = await api.POST("/api/v1/salary-bands/{category}", {
    params: { path: { category } },
    body: input,
  });
  return ensure(data, response);
}

/** RES-5/RES-7: sales and budget only; the recalculated result view comes back from the server. */
export async function saveResultInputs(
  periodId: number,
  input: ResultInputsInput,
): Promise<CompensationResult> {
  const { data, response } = await api.POST("/api/v1/results/{periodId}/inputs", {
    params: { path: { periodId } },
    body: input,
  });
  return ensure(data, response);
}

// ---------------------------------------------------------------- company (F6)

/** F6: renames the company of the active tenant; the command answers the whole profile view. */
export async function updateCompanyName(input: CompanyNameInput): Promise<CompanyCommand> {
  const { data, response } = await api.PUT("/api/v1/company/name", { body: input });
  return ensure(data, response);
}

/**
 * F6: replaces the whole scale of one category. The server validates the scale (starts at 0,
 * contiguous, non-overlapping, positive salary) and answers `400` with a sanitized problem when the
 * replacement is rejected, so the previously stored scale is never lost by a client mistake.
 */
export async function replaceCompanyScale(
  category: 1 | 2,
  input: CompanyScaleInput,
): Promise<CompanyCommand> {
  const { data, response } = await api.PUT("/api/v1/company/scales/{category}", {
    params: { path: { category } },
    body: input,
  });
  return ensure(data, response);
}

/**
 * F7/T1-03: creates the company of the active tenant in one transactional step. The sector and the
 * product/service must be ids of the shared reference catalogs; the server rejects a foreign id,
 * a tenant that already owns a company and a reference tenant with a sanitized problem.
 */
export async function onboardCompany(input: OnboardCompanyInput): Promise<CompanyCommand> {
  const { data, response } = await api.POST("/api/v1/company/onboarding", { body: input });
  return ensure(data, response);
}

// ---------------------------------------------------------------- users (F6)

export async function createUser(input: CreateUserInput): Promise<UserCommand> {
  const { data, response } = await api.POST("/api/v1/users", { body: input });
  return ensure(data, response);
}

export async function updateUser(userId: number, input: UpdateUserInput): Promise<UserCommand> {
  const { data, response } = await api.PUT("/api/v1/users/{userId}", {
    params: { path: { userId } },
    body: input,
  });
  return ensure(data, response);
}

/** `Users.Delete` is a deactivation: the account keeps its history and can no longer sign in. */
export async function deactivateUser(userId: number): Promise<UserCommand> {
  const { data, response } = await api.POST("/api/v1/users/{userId}/deactivate", {
    params: { path: { userId } },
  });
  return ensure(data, response);
}

// ---------------------------------------------------------------- catalogs (F6)

export async function createInterestLink(input: InterestLinkInput): Promise<InterestLinkCommand> {
  const { data, response } = await api.POST("/api/v1/catalogs/links", { body: input });
  return ensure(data, response);
}

export async function updateInterestLink(
  linkId: number,
  input: InterestLinkInput,
): Promise<InterestLinkCommand> {
  const { data, response } = await api.PUT("/api/v1/catalogs/links/{linkId}", {
    params: { path: { linkId } },
    body: input,
  });
  return ensure(data, response);
}

/**
 * F6: the two catalog deactivations answer `204 No Content` with an empty body — those read models
 * are active-only, so a deactivated row is no longer part of what the matching `GET` returns.
 * Success is `response.ok` here; there is no row to return.
 */
export async function deactivateInterestLink(linkId: number): Promise<void> {
  const { response } = await api.POST("/api/v1/catalogs/links/{linkId}/deactivate", {
    params: { path: { linkId } },
  });
  if (!response.ok) throw fail(response.status);
}

export async function createGlossaryEntry(
  input: GlossaryEntryInput,
): Promise<GlossaryEntryCommand> {
  const { data, response } = await api.POST("/api/v1/catalogs/glossary", { body: input });
  return ensure(data, response);
}

export async function updateGlossaryEntry(
  entryId: number,
  input: GlossaryEntryInput,
): Promise<GlossaryEntryCommand> {
  const { data, response } = await api.PUT("/api/v1/catalogs/glossary/{entryId}", {
    params: { path: { entryId } },
    body: input,
  });
  return ensure(data, response);
}

/** Same `204 No Content` contract as the link deactivation. */
export async function deactivateGlossaryEntry(entryId: number): Promise<void> {
  const { response } = await api.POST("/api/v1/catalogs/glossary/{entryId}/deactivate", {
    params: { path: { entryId } },
  });
  if (!response.ok) throw fail(response.status);
}

// ---------------------------------------------------------------- documents (F7)

/**
 * F7/T1-13: uploads one document as multipart. The closed content-type allowlist, the size limit,
 * the content sniffing, the randomized stored name and the storage path are decided by the server;
 * the screen only forwards the file the user picked and never reads or validates its bytes.
 */
export async function uploadDocument(file: File): Promise<DocumentCommand> {
  const form = new FormData();
  form.append("file", file);
  const { data, response } = await api.POST("/api/v1/catalogs/documents", {
    body: form as unknown as UploadFormBody<"/api/v1/catalogs/documents">,
  });
  return ensure(data, response);
}

/** Same `204 No Content` contract as the link and glossary deactivations (the list is active-only). */
export async function deactivateDocument(documentId: number): Promise<void> {
  const { response } = await api.POST("/api/v1/catalogs/documents/{documentId}/deactivate", {
    params: { path: { documentId } },
  });
  if (!response.ok) throw fail(response.status);
}

// ---------------------------------------------------------------- staged imports (F7)

/**
 * BEN/Slice2 staged import. The upload only writes staging and quarantine rows: merging into the
 * live tables is a separate authorized step that this command never triggers. The pipeline decides
 * the text format, the encoding and the headers, so the browser never parses the CSV.
 */
export async function importSlice2(file: File): Promise<ImportReportCommand> {
  const form = new FormData();
  form.append("file", file);
  const { data, response } = await api.POST("/api/v1/imports/slice2", {
    body: form as unknown as UploadFormBody<"/api/v1/imports/slice2">,
  });
  return ensure(data, response);
}

/** Same staged-import contract as the Slice 2 upload, with the benefits pipeline. */
export async function importBenefits(file: File): Promise<ImportReportCommand> {
  const form = new FormData();
  form.append("file", file);
  const { data, response } = await api.POST("/api/v1/imports/benefits", {
    body: form as unknown as UploadFormBody<"/api/v1/imports/benefits">,
  });
  return ensure(data, response);
}

/**
 * Re-reads the report of an already completed batch, for example to confirm an idempotent replay
 * (`wasIdempotentReplay`) without importing the file again. The panel renders the report the upload
 * answers; this read is the same projection.
 */
export async function getSlice2Report(batchId: string): Promise<ImportReportCommand> {
  const { data, response } = await api.GET("/api/v1/imports/slice2/{batchId}", {
    params: { path: { batchId } },
  });
  return ensure(data, response);
}

export async function getBenefitsReport(batchId: string): Promise<ImportReportCommand> {
  const { data, response } = await api.GET("/api/v1/imports/benefits/{batchId}", {
    params: { path: { batchId } },
  });
  return ensure(data, response);
}

// ---------------------------------------------------------------- performance

export async function createPerformanceEvaluation(
  input: CreatePerformanceInput,
): Promise<PerformanceCommand> {
  const { data, response } = await api.POST("/api/v1/performance", { body: input });
  return ensure(data, response);
}

export async function ratePerformanceTask(
  evaluationId: number,
  taskId: number,
  quality: number,
): Promise<PerformanceCommand> {
  const { data, response } = await api.POST(
    "/api/v1/performance/{evaluationId}/tasks/{taskId}/rating",
    {
      params: { path: { evaluationId, taskId } },
      body: { quality },
    },
  );
  return ensure(data, response);
}

export async function ratePerformanceCompetency(
  evaluationId: number,
  competencyId: number,
  rango: number,
): Promise<PerformanceCommand> {
  const { data, response } = await api.POST(
    "/api/v1/performance/{evaluationId}/competencies/{competencyId}/rating",
    {
      params: { path: { evaluationId, competencyId } },
      body: { rango },
    },
  );
  return ensure(data, response);
}

/** DES-1/DES-2: the server recomputes both scores and locks the evaluation. */
export async function finalizePerformanceEvaluation(
  evaluationId: number,
): Promise<PerformanceCommand> {
  const { data, response } = await api.POST("/api/v1/performance/{evaluationId}/finalize", {
    params: { path: { evaluationId } },
  });
  return ensure(data, response);
}

// ---------------------------------------------------------------- performance structure (H-04)

export async function addPerformanceObjective(
  evaluationId: number,
  input: SavePerformanceObjectiveInput,
): Promise<PerformanceDetailCommand> {
  const { data, response } = await api.POST(
    "/api/v1/performance/{evaluationId}/objectives",
    { params: { path: { evaluationId } }, body: input },
  );
  return ensure(data, response);
}

export async function updatePerformanceObjective(
  evaluationId: number,
  objectiveId: number,
  input: SavePerformanceObjectiveInput,
): Promise<PerformanceDetailCommand> {
  const { data, response } = await api.PUT(
    "/api/v1/performance/{evaluationId}/objectives/{objectiveId}",
    { params: { path: { evaluationId, objectiveId } }, body: input },
  );
  return ensure(data, response);
}

export async function deletePerformanceObjective(
  evaluationId: number,
  objectiveId: number,
): Promise<PerformanceDetailCommand> {
  const { data, response } = await api.DELETE(
    "/api/v1/performance/{evaluationId}/objectives/{objectiveId}",
    { params: { path: { evaluationId, objectiveId } } },
  );
  return ensure(data, response);
}

export async function addPerformanceTask(
  evaluationId: number,
  objectiveId: number,
  input: AddPerformanceTaskInput,
): Promise<PerformanceDetailCommand> {
  const { data, response } = await api.POST(
    "/api/v1/performance/{evaluationId}/objectives/{objectiveId}/tasks",
    { params: { path: { evaluationId, objectiveId } }, body: input },
  );
  return ensure(data, response);
}

export async function updatePerformanceTask(
  evaluationId: number,
  taskId: number,
  input: UpdatePerformanceTaskInput,
): Promise<PerformanceDetailCommand> {
  const { data, response } = await api.PUT(
    "/api/v1/performance/{evaluationId}/tasks/{taskId}",
    { params: { path: { evaluationId, taskId } }, body: input },
  );
  return ensure(data, response);
}

export async function deletePerformanceTask(
  evaluationId: number,
  taskId: number,
): Promise<PerformanceDetailCommand> {
  const { data, response } = await api.DELETE(
    "/api/v1/performance/{evaluationId}/tasks/{taskId}",
    { params: { path: { evaluationId, taskId } } },
  );
  return ensure(data, response);
}

// ---------------------------------------------------------------- account (R-ACC)

/** Server `code` extensions of the self-scoped credential commands, rendered in Spanish. */
const ACCOUNT_ERROR_MESSAGES: Readonly<Record<string, string>> = {
  account_not_found: "La sesión no corresponde a una cuenta activa.",
  duplicate_email: "Esa dirección ya está asociada a otra cuenta.",
  invalid_current_password: "La contraseña actual no coincide. No se cambió nada.",
  invalid_email: "Escriba una dirección de correo válida, sin nombre visible ni espacios.",
  same_password: "La contraseña nueva debe ser distinta de la actual.",
  weak_password: "La contraseña nueva no cumple la política mínima de longitud y composición.",
};

/** R-ACC: the caller's own profile. `Profile.Read` is granted to every authenticated user. */
export async function getAccountProfile(): Promise<AccountProfile> {
  const { data, error, response } = await api.GET("/api/v1/account/profile");
  return ensureWithMessages(data, response, error, ACCOUNT_ERROR_MESSAGES);
}

/**
 * R-ACC: changes the caller's own email. The server validates the current password, the format and
 * the uniqueness; it also rotates the security stamp, so the 200 re-issues the session cookie and
 * returns a fresh CSRF token, which is stored here for the next command.
 */
export async function changeAccountEmail(
  input: AccountEmailInput,
): Promise<AccountCredentialChanged> {
  const { data, error, response } = await api.PUT("/api/v1/account/email", { body: input });
  const changed = ensureWithMessages(data, response, error, ACCOUNT_ERROR_MESSAGES);
  setCsrfToken(changed.csrfToken);
  return changed;
}

/** R-ACC: same rotation contract as the email change; the password policy belongs to the server. */
export async function changeAccountPassword(
  input: AccountPasswordInput,
): Promise<AccountCredentialChanged> {
  const { data, error, response } = await api.POST("/api/v1/account/password", { body: input });
  const changed = ensureWithMessages(data, response, error, ACCOUNT_ERROR_MESSAGES);
  setCsrfToken(changed.csrfToken);
  return changed;
}

// ---------------------------------------------------------------- reference data (R-83)

/**
 * Server `code` extensions of the shared reference catalogs. Like `ACCOUNT_ERROR_MESSAGES`, these
 * are translated at the response boundary; the catalog type, the name and the sharing flag are
 * always judged by the server.
 */
const REFERENCE_CATALOG_ERROR_MESSAGES: Readonly<Record<string, string>> = {
  reference_catalog_duplicate:
    "Ya existe un registro con ese nombre y tipo en el catálogo compartido.",
  reference_catalog_forbidden: "Esta operación requiere el rol de administrador de plataforma.",
  reference_catalog_invalid_name:
    "El nombre no puede estar vacío ni exceder la longitud permitida.",
  reference_catalog_invalid_shared:
    "El indicador de compartición no es válido para este tipo de catálogo.",
  reference_catalog_invalid_type: "El tipo de catálogo no es válido.",
  reference_catalog_not_found: "El registro ya no existe en el catálogo compartido.",
};

/**
 * R-83: lists the shared catalogs of the reference tenant. `type` is the server's `CatalogType`
 * name; omitting it returns every catalog. The screen reads the unfiltered list so the filter
 * options come from the server instead of a hand-written list.
 */
export async function getReferenceCatalog(type?: string): Promise<ReferenceCatalogList> {
  const { data, error, response } = await api.GET("/api/v1/reference-data", {
    params: { query: type === undefined ? {} : { type } },
  });
  return ensureWithMessages(data, response, error, REFERENCE_CATALOG_ERROR_MESSAGES);
}

/**
 * R-83: the catalog type names the write endpoints accept, in the server's order. The create form
 * is fed from this read instead of the types observed in the current rows, so the first record of
 * an empty catalog can still be created and the client never invents a type.
 */
export async function getReferenceCatalogTypes(): Promise<ReferenceCatalogTypes> {
  const { data, error, response } = await api.GET("/api/v1/reference-data/types");
  return ensureWithMessages(data, response, error, REFERENCE_CATALOG_ERROR_MESSAGES);
}

export async function createReferenceCatalog(
  input: CreateReferenceCatalogInput,
): Promise<ReferenceCatalogItem> {
  const { data, error, response } = await api.POST("/api/v1/reference-data", { body: input });
  return ensureWithMessages(data, response, error, REFERENCE_CATALOG_ERROR_MESSAGES);
}

export async function renameReferenceCatalog(
  itemId: number,
  name: string,
): Promise<ReferenceCatalogItem> {
  const { data, error, response } = await api.PATCH("/api/v1/reference-data/{itemId}", {
    params: { path: { itemId } },
    body: { name },
  });
  return ensureWithMessages(data, response, error, REFERENCE_CATALOG_ERROR_MESSAGES);
}

export async function activateReferenceCatalogItem(itemId: number): Promise<ReferenceCatalogItem> {
  const { data, error, response } = await api.POST("/api/v1/reference-data/{itemId}/activate", {
    params: { path: { itemId } },
  });
  return ensureWithMessages(data, response, error, REFERENCE_CATALOG_ERROR_MESSAGES);
}

export async function deactivateReferenceCatalogItem(
  itemId: number,
): Promise<ReferenceCatalogItem> {
  const { data, error, response } = await api.POST("/api/v1/reference-data/{itemId}/deactivate", {
    params: { path: { itemId } },
  });
  return ensureWithMessages(data, response, error, REFERENCE_CATALOG_ERROR_MESSAGES);
}
