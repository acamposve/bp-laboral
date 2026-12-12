import { useState } from "react";

import { Banner, Loading } from "../components/Status";
import { DataState, PageHeader, Section, useDomainData } from "../components/domain/DomainUI";
import { EmailChangePanel, PasswordChangePanel } from "../components/domain/AccountPanels";
import {
  CatalogWritePanel,
  CompanyNamePanel,
  CompanyScalePanel,
  UserAdminPanel,
} from "../components/domain/WorkspaceMutations";
import { getAccountProfile } from "../api/commands";
import type { AccountProfile } from "../api/commands";
import {
  getCompany,
  getDocuments,
  getGlossary,
  getInterestLinks,
  getSharedCatalog,
  getUsers,
} from "../api/workspace";
import { isReadOnly } from "../session/access";
import { useSession } from "../session/SessionContext";
import type { ApiSession } from "../api/session";
import { catalogTypeLabel, formatBytes, formatDate } from "../lib/format";

/**
 * F5 read screens that were still Razor-only: account summary, company, user administration and
 * the four catalog/content sections. Every screen renders server data as-is; the SPA never
 * derives a business value, only formats dates and byte counts for display.
 */

const CATEGORY_LABELS: Record<string, string> = {
  Administrative: "Administrativo",
  Plant: "Taller",
};

const ROLE_LABELS: Record<string, string> = {
  Customer: "Cliente",
  PlatformAdmin: "Administrador de plataforma",
  TenantAdmin: "Administrador del tenant",
  Trial: "Prueba",
};

const STATUS_LABELS: Record<string, string> = {
  Active: "Activo",
  Inactive: "Inactivo",
};

const TENANT_KIND_LABELS: Record<string, string> = {
  Customer: "Cliente",
  ReferenceTest: "Referencia/pruebas",
};

const PERMISSION_SUBJECTS: Record<string, string> = {
  Benefits: "los beneficios",
  Companies: "la empresa",
  Departments: "los departamentos",
  Documents: "los documentos",
  Glossary: "el glosario",
  Jobs: "los cargos",
  Links: "los enlaces de interés",
  Payroll: "la nómina",
  Profile: "el perfil propio",
  Results: "los resultados de compensación",
  Roles: "los roles del tenant",
  SalaryBands: "las bandas salariales",
  SharedCatalog: "los catálogos compartidos",
  Users: "los usuarios del tenant",
  Valuation: "la valoración de cargos",
};

const PERMISSION_ACTIONS: Record<string, string> = {
  // `Delete` is a deactivation in the closed server catalog: users are never physically removed.
  Create: "Crear",
  Delete: "Desactivar",
  Manage: "Gestionar",
  Read: "Consultar",
  Update: "Actualizar",
};

function label(map: Record<string, string>, value: string): string {
  return map[value] ?? value;
}

/**
 * Only an absolute `http`/`https` URL becomes a clickable link. The address is tenant-editable
 * data, so any other scheme (`javascript:`, `data:`, `vbscript:`, relative or unparsable text) is
 * rendered as plain text instead of an anchor: the CSP stays same-origin and the SPA never creates
 * a script-executing href.
 */
function safeHref(url: string): string | null {
  try {
    const parsed = new URL(url);
    return parsed.protocol === "http:" || parsed.protocol === "https:" ? parsed.toString() : null;
  } catch {
    return null;
  }
}

/**
 * Translates a permission name from the closed server catalog into a Spanish description of what
 * it grants. Only permissions present in the session are rendered; unknown names fall back to an
 * honest generic description instead of inventing a capability.
 */
function describePermission(permission: string): string {
  const [prefix, action] = permission.split(".");
  const verb = action ? PERMISSION_ACTIONS[action] : undefined;
  const subject = PERMISSION_SUBJECTS[prefix];
  if (!verb || !subject)
    return "Permiso del catálogo del servidor; esta pantalla no lo interpreta.";
  return `${verb} ${subject}.`;
}

function ReadOnlyBanner() {
  const { session } = useSession();
  if (!isReadOnly(session)) return null;
  return (
    <Banner tone="warn">
      Contexto de referencia: solo lectura. No se ofrecen mutaciones sobre esta sección.
    </Banner>
  );
}

function AccountSummary({ session }: { session: ApiSession }) {
  const readOnly = isReadOnly(session);
  return (
    <>
      <Section title="Datos de la sesión">
        <dl>
          <dt>Identidad</dt>
          <dd>{session.identity.displayName}</dd>
          <dt>Identificador de la identidad</dt>
          <dd>{String(session.identity.userId)}</dd>
          <dt>Roles</dt>
          <dd>
            {session.identity.roles.length > 0
              ? session.identity.roles.join(", ")
              : "Sin roles asignados"}
          </dd>
          <dt>Tenant</dt>
          <dd>
            {session.tenant.tenantId === null ? "No aplica" : String(session.tenant.tenantId)}
          </dd>
          <dt>Tipo de tenant</dt>
          <dd>
            {session.tenant.kind === null
              ? "No definido"
              : label(TENANT_KIND_LABELS, session.tenant.kind)}
          </dd>
          <dt>Contexto de referencia (solo lectura)</dt>
          <dd>{readOnly ? "Sí" : "No"}</dd>
        </dl>
      </Section>
      <Section title="Permisos efectivos">
        <table className="data-table">
          <caption>
            Permisos efectivos de la sesión; los concede el servidor y aquí solo se muestran.
          </caption>
          <thead>
            <tr>
              <th scope="col">Permiso</th>
              <th scope="col">Qué permite</th>
            </tr>
          </thead>
          <tbody>
            {session.permissions.map((permission) => (
              <tr key={permission}>
                <th scope="row">{permission}</th>
                <td>{describePermission(permission)}</td>
              </tr>
            ))}
          </tbody>
        </table>
        {session.permissions.length === 0 ? (
          <p role="status">La sesión no tiene permisos asignados.</p>
        ) : null}
      </Section>
    </>
  );
}

function ProfileSummary({ profile }: { profile: AccountProfile }) {
  return (
    <Section title="Perfil de la cuenta">
      <dl>
        <dt>Correo electrónico</dt>
        <dd>{profile.email}</dd>
        <dt>Rol</dt>
        <dd>{label(ROLE_LABELS, profile.role)}</dd>
        <dt>Estado</dt>
        <dd>{label(STATUS_LABELS, profile.status)}</dd>
        <dt>Cuenta de prueba</dt>
        <dd>{profile.isTrial ? "Sí" : "No"}</dd>
        <dt>Fin de la prueba</dt>
        <dd>{formatDate(profile.trialEndsAtUtc)}</dd>
        <dt>Tenant</dt>
        <dd>{String(profile.tenantId)}</dd>
        <dt>Tipo de tenant</dt>
        <dd>{label(TENANT_KIND_LABELS, profile.tenantKind)}</dd>
      </dl>
      <p className="field-hint">
        Los valores del perfil los entrega el servidor; esta pantalla solo los muestra.
      </p>
    </Section>
  );
}

export function AccountPage() {
  const { session, loading, error, refresh } = useSession();
  const [profileAfterChange, setProfileAfterChange] = useState<AccountProfile | null>(null);
  const {
    data: loadedProfile,
    loading: profileLoading,
    error: profileError,
  } = useDomainData(
    () => (session ? getAccountProfile() : Promise.resolve(null)),
    [session === null],
  );
  const profile =
    profileAfterChange !== null &&
    String(profileAfterChange.userId) === String(session?.identity.userId)
      ? profileAfterChange
      : loadedProfile;

  /**
   * The email change rotates the security stamp and re-issues the cookie, so the identity shown by
   * the session context must be re-read. The profile returned by the 200 is shown immediately;
   * the session refresh keeps the rest of the shell consistent.
   */
  async function handleProfileChanged(next: AccountProfile) {
    setProfileAfterChange(next);
    await refresh();
  }

  return (
    <>
      <PageHeader
        title="Mi cuenta"
        description="Datos de la sesión efectiva y del perfil de la cuenta, con el cambio de correo y de contraseña propios."
      />
      {loading ? <Loading label="Cargando la sesión…" /> : null}
      {!loading && error ? <Banner tone="error">{error}</Banner> : null}
      {!loading && !error && !session ? (
        <p role="status">
          No hay una sesión iniciada. Inicie sesión para consultar los datos de su cuenta.
        </p>
      ) : null}
      {session ? <AccountSummary session={session} /> : null}
      {session ? (
        <>
          {profileLoading ? <Loading label="Cargando el perfil…" /> : null}
          {!profileLoading && profileError ? <Banner tone="error">{profileError}</Banner> : null}
          {profile ? <ProfileSummary profile={profile} /> : null}
          <EmailChangePanel onChanged={handleProfileChanged} />
          <PasswordChangePanel />
        </>
      ) : null}
    </>
  );
}

export function CompanyPage() {
  const { data, loading, error, reload } = useDomainData(getCompany);
  const scales = data?.scales ?? [];
  const empty = !loading && !error && (data === null || scales.length === 0);
  return (
    <>
      <PageHeader
        title="Empresa"
        description="Datos de la empresa del tenant activo y sus escalas salariales; los valores provienen del servidor."
      />
      <ReadOnlyBanner />
      <DataState loading={loading} error={error} empty={empty} />
      {empty ? (
        <p className="field-hint">La empresa de este tenant todavía no está configurada.</p>
      ) : null}
      {data ? (
        <Section title="Datos de la empresa">
          <dl>
            <dt>Nombre</dt>
            <dd>{data.name}</dd>
            <dt>Sectores</dt>
            <dd>
              {data.sectors.length > 0 ? data.sectors.join(", ") : "Sin sectores registrados"}
            </dd>
            <dt>Productos y servicios</dt>
            <dd>
              {data.productServices.length > 0
                ? data.productServices.join(", ")
                : "Sin productos ni servicios registrados"}
            </dd>
          </dl>
        </Section>
      ) : null}
      {scales.length > 0 ? (
        <Section title="Escalas salariales">
          <table className="data-table">
            <caption>
              Escalas salariales configuradas para la empresa; tramos y rango de puntos según el
              servidor.
            </caption>
            <thead>
              <tr>
                <th scope="col">Categoría</th>
                <th scope="col">Tramos</th>
                <th scope="col">Desde</th>
                <th scope="col">Hasta</th>
              </tr>
            </thead>
            <tbody>
              {scales.map((scale, index) => (
                <tr key={`${scale.category}-${index}`}>
                  <th scope="row">{label(CATEGORY_LABELS, scale.category)}</th>
                  <td>{String(scale.bandCount)}</td>
                  <td>{String(scale.fromPoints)}</td>
                  <td>{String(scale.toPoints)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </Section>
      ) : null}
      {data ? (
        <>
          <CompanyNamePanel profile={data} onChanged={reload} />
          <CompanyScalePanel profile={data} onChanged={reload} />
        </>
      ) : null}
      <p className="field-hint">
        Limitación conocida: el alta de la empresa (onboarding) y la edición de sectores y productos
        y servicios siguen pendientes porque todavía no existe un comando <code>/api/v1</code> que
        los exponga. El nombre de la empresa y las escalas salariales ya se editan en esta pantalla.
      </p>
    </>
  );
}

export function AdministrationPage() {
  const { data, loading, error, reload } = useDomainData(getUsers);
  const rows = data ?? [];
  return (
    <>
      <PageHeader
        title="Administración de usuarios"
        description="Usuarios del tenant activo con rol, estado y vigencia de prueba; los datos provienen del servidor."
      />
      <DataState loading={loading} error={error} empty={!loading && !error && rows.length === 0} />
      {rows.length > 0 ? (
        <Section title="Usuarios del tenant">
          <table className="data-table">
            <caption>
              Usuarios del tenant; esta pantalla no muestra contraseñas ni resúmenes de
              credenciales.
            </caption>
            <thead>
              <tr>
                <th scope="col">Correo</th>
                <th scope="col">Rol</th>
                <th scope="col">Estado</th>
                <th scope="col">Prueba</th>
                <th scope="col">Fin de prueba</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((row) => (
                <tr key={String(row.id)}>
                  <th scope="row">{row.email}</th>
                  <td>{label(ROLE_LABELS, row.role)}</td>
                  <td>{label(STATUS_LABELS, row.status)}</td>
                  <td>{row.isTrial ? "Sí" : "No"}</td>
                  <td>{formatDate(row.trialEndsAtUtc)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </Section>
      ) : null}
      <UserAdminPanel users={rows} onChanged={reload} />
      <p className="field-hint">
        Limitación conocida: no hay comando <code>/api/v1</code> para restaurar una cuenta
        desactivada ni para ajustar la vigencia de la prueba. La desactivación no borra el usuario:
        le retira el acceso y conserva el registro para auditoría.
      </p>
    </>
  );
}

export function CatalogsPage() {
  const { data, loading, error, reload } = useDomainData(async () => {
    const [catalogs, documents, links, glossary] = await Promise.all([
      getSharedCatalog(),
      getDocuments(),
      getInterestLinks(),
      getGlossary(),
    ]);
    return { catalogs, documents, links, glossary };
  }, []);
  const total =
    (data?.catalogs.length ?? 0) +
    (data?.documents.length ?? 0) +
    (data?.links.length ?? 0) +
    (data?.glossary.length ?? 0);
  return (
    <>
      <PageHeader
        title="Catálogos y contenido"
        description="Catálogos compartidos de referencia, documentos, enlaces de interés y glosario del tenant activo."
      />
      <DataState
        loading={loading}
        error={error}
        empty={!loading && !error && (data === null || total === 0)}
      />
      {data ? (
        <>
          <Section title="Catálogos compartidos">
            <table className="data-table">
              <caption>
                Catálogos compartidos de solo lectura que el tenant cliente puede consultar como
                referencia; no se editan desde esta aplicación.
              </caption>
              <thead>
                <tr>
                  <th scope="col">Tipo</th>
                  <th scope="col">Nombre</th>
                </tr>
              </thead>
              <tbody>
                {data.catalogs.map((item) => (
                  <tr key={String(item.id)}>
                    <td>{catalogTypeLabel(item.catalogType)}</td>
                    <th scope="row">{item.name}</th>
                  </tr>
                ))}
              </tbody>
            </table>
          </Section>
          <Section title="Documentos">
            <table className="data-table">
              <caption>
                Documentos cargados en el tenant, con tamaño en bytes informado por el servidor.
              </caption>
              <thead>
                <tr>
                  <th scope="col">Nombre</th>
                  <th scope="col">Tipo</th>
                  <th scope="col">Tamaño</th>
                  <th scope="col">Cargado</th>
                  <th scope="col">Estado</th>
                </tr>
              </thead>
              <tbody>
                {data.documents.map((entry) => (
                  <tr key={String(entry.id)}>
                    <th scope="row">{entry.originalName}</th>
                    <td>{entry.contentType}</td>
                    <td>{formatBytes(entry.sizeBytes)}</td>
                    <td>{formatDate(entry.uploadedAtUtc)}</td>
                    <td>{entry.isActive ? "Activo" : "Inactivo"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </Section>
          <Section title="Enlaces de interés">
            <table className="data-table">
              <caption>Enlaces de interés del tenant; la dirección la entrega el servidor.</caption>
              <thead>
                <tr>
                  <th scope="col">Título</th>
                  <th scope="col">URL</th>
                  <th scope="col">Estado</th>
                  <th scope="col">Actualizado</th>
                </tr>
              </thead>
              <tbody>
                {data.links.map((link) => {
                  const href = safeHref(link.url);
                  return (
                    <tr key={String(link.id)}>
                      <th scope="row">{link.title}</th>
                      <td>
                        {href ? (
                          <a href={href} rel="noreferrer noopener">
                            {link.url}
                          </a>
                        ) : (
                          link.url
                        )}
                      </td>
                      <td>{link.isActive ? "Activo" : "Inactivo"}</td>
                      <td>{formatDate(link.updatedAt)}</td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </Section>
          <Section title="Glosario">
            <table className="data-table">
              <caption>Términos del glosario del tenant con su definición registrada.</caption>
              <thead>
                <tr>
                  <th scope="col">Término</th>
                  <th scope="col">Definición</th>
                  <th scope="col">Estado</th>
                </tr>
              </thead>
              <tbody>
                {data.glossary.map((entry) => (
                  <tr key={String(entry.id)}>
                    <th scope="row">{entry.term}</th>
                    <td>{entry.definition}</td>
                    <td>{entry.isActive ? "Activo" : "Inactivo"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </Section>
          <CatalogWritePanel links={data.links} glossary={data.glossary} onChanged={reload} />
        </>
      ) : null}
      <p className="field-hint">
        Limitación conocida: la carga de documentos no se ofrece en esta pantalla porque el comando
        de carga es multipart y la aplicación todavía no lo expone. Nota de trazabilidad: en F5 la
        limitación declarada era «Cargar documentos, editar enlaces y editar el glosario»; los
        enlaces de interés y el glosario ya se editan aquí y solo queda pendiente la carga de
        documentos.
      </p>
    </>
  );
}
