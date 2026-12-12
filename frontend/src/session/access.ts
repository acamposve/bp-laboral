import type { ApiSession } from "../api/session";

/** A permission name from the closed server catalog (`AuthorizationPolicies`). */
export type Permission =
  | "Departments.Manage"
  | "Jobs.Manage"
  | "Valuation.Manage"
  | "SalaryBands.Manage"
  | "Results.Manage"
  | "Payroll.Manage"
  | "Benefits.Manage"
  | "Performance.Manage"
  | "Roles.Manage"
  | "Companies.Update"
  | "Companies.Create"
  | "Documents.Update"
  | "PlatformManage"
  | "Users.Create"
  | "Users.Update"
  | "Users.Delete"
  | "Links.Update"
  | "Glossary.Update";

export function hasPermission(session: ApiSession | null, permission: Permission): boolean {
  if (permission === "PlatformManage") {
    // `Platform.Manage` is the only platform-admin-only policy of the server catalog: it is
    // authorized with the `PlatformAdmin` role and deliberately never emitted as a permission
    // claim (`UserClaimsFactory` skips every `PlatformAdminOnly` policy). The capability therefore
    // travels in the session as `tenant.isPlatformAdmin`; reading the claim list here would hide
    // every platform write surface from the only role allowed to use it.
    return session?.tenant.isPlatformAdmin === true;
  }

  return session?.permissions.includes(permission) ?? false;
}

/**
 * A-003 / D-06: tenants `83`, `0` and `1` are reference/read-only. The server rejects their
 * writes fail-closed; the SPA additionally never offers the control (UX only, never the
 * authorization decision).
 */
export function isReadOnly(session: ApiSession | null): boolean {
  return session?.tenant.isReadOnly === true || session?.tenant.isReference === true;
}

/** True only when the session holds the permission *and* the tenant accepts writes. */
export function canWrite(session: ApiSession | null, permission: Permission): boolean {
  return hasPermission(session, permission) && !isReadOnly(session);
}

/**
 * Reason shown next to a disabled write control. The read-only wording deliberately does not repeat
 * the screen banner ("Contexto de referencia: solo lectura"): the panel explanation and the banner
 * are different messages, so a reader hears which of the two gates closed the form.
 */
export function writeBlockReason(session: ApiSession | null): string {
  if (isReadOnly(session)) {
    return "Tenant de referencia de solo lectura. Las acciones de escritura están deshabilitadas.";
  }

  return "Su rol no incluye permiso de escritura sobre este módulo.";
}
