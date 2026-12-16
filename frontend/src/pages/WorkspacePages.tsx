import { Hint } from "../components/ui/Text";
import { Table, TableBody, TableCell, TableContainer, TableHead, TableRow } from "@mui/material";
import Box from "@mui/material/Box";
import { useState } from "react";
import { useEffect } from "react";
import { useLocation, useNavigate, useSearchParams } from "react-router";

import { Banner, Loading } from "../components/Status";
import { DetailList } from "../components/ui/DetailList";
import { KpiRow } from "../components/ui/KpiRow";
import { ReadOnlyBanner } from "../components/ui/ReadOnlyBanner";
import { StatusBadge } from "../components/ui/StatusBadge";
import { SubmoduleTabPanel, SubmoduleTabs } from "../components/ui/SubmoduleTabs";
import { DataState, PageHeader, Section, useDomainData } from "../components/domain/DomainUI";
import { EmailChangePanel, PasswordChangePanel } from "../components/domain/AccountPanels";
import {
  CompanyNamePanel,
  CompanyScalePanel,
  UserAdminPanel,
  UserRowActions,
} from "../components/domain/WorkspaceMutations";
import {
  GlossaryCreatePanel,
  GlossaryRowActions,
  LinkCreatePanel,
  LinkRowActions,
} from "../components/domain/CatalogMutations";
import { getAccountProfile } from "../api/commands";
import type { AccountProfile } from "../api/commands";
import {
  getCompany,
  getGlossary,
  getInterestLinks,
  getSharedCatalog,
  getUsers,
} from "../api/workspace";
import { isReadOnly } from "../session/access";
import { useSession } from "../session/SessionContext";
import type { ApiSession } from "../api/session";
import { catalogTypeLabel, formatDate } from "../lib/format";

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

function AccountSummary({ session }: { session: ApiSession }) {
  const readOnly = isReadOnly(session);
  return (
    <>
      <Section title="Datos de la sesión">
        <DetailList
          items={[
            { label: "Identidad", value: session.identity.displayName },
            {
              label: "Identificador de la identidad",
              value: String(session.identity.userId),
            },
            {
              label: "Roles",
              value:
                session.identity.roles.length > 0
                  ? session.identity.roles.join(", ")
                  : "Sin roles asignados",
            },
            {
              label: "Tenant",
              value:
                session.tenant.tenantId === null ? "No aplica" : String(session.tenant.tenantId),
            },
            {
              label: "Tipo de tenant",
              value:
                session.tenant.kind === null
                  ? "No definido"
                  : label(TENANT_KIND_LABELS, session.tenant.kind),
            },
            {
              label: "Contexto de referencia (solo lectura)",
              value: readOnly ? "Sí" : "No",
            },
          ]}
        />
      </Section>
      <Section title="Permisos efectivos">
        <TableContainer sx={{ mb: 2 }}>
          <Table size="small">
            <caption>
              Permisos efectivos de la sesión; los concede el servidor y aquí solo se muestran.
            </caption>
            <TableHead>
              <TableRow>
                <TableCell component="th" scope="col">
                  Permiso
                </TableCell>
                <TableCell component="th" scope="col">
                  Qué permite
                </TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {session.permissions.map((permission) => (
                <TableRow key={permission}>
                  <TableCell component="th" scope="row">
                    {permission}
                  </TableCell>
                  <TableCell>{describePermission(permission)}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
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
      <DetailList
        items={[
          { label: "Correo electrónico", value: profile.email },
          { label: "Rol", value: label(ROLE_LABELS, profile.role) },
          { label: "Estado", value: label(STATUS_LABELS, profile.status) },
          { label: "Cuenta de prueba", value: profile.isTrial ? "Sí" : "No" },
          { label: "Fin de la prueba", value: formatDate(profile.trialEndsAtUtc) },
          { label: "Tenant", value: String(profile.tenantId) },
          { label: "Tipo de tenant", value: label(TENANT_KIND_LABELS, profile.tenantKind) },
        ]}
      />
      <Hint>Los valores del perfil los entrega el servidor; esta pantalla solo los muestra.</Hint>
    </Section>
  );
}

export function AccountPage() {
  const { session, loading, error, refresh } = useSession();
  const [searchParams, setSearchParams] = useSearchParams();
  const activeTab = searchParams.get("tab") === "seguridad" ? "seguridad" : "perfil";
  const setActiveTab = (tabId: string) => {
    const next = new URLSearchParams(searchParams);
    next.set("tab", tabId);
    setSearchParams(next, { replace: false });
  };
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
      {session ? (
        <>
          {profileLoading ? <Loading label="Cargando el perfil…" /> : null}
          {!profileLoading && profileError ? <Banner tone="error">{profileError}</Banner> : null}
          <SubmoduleTabs
            id="cuenta-tabs"
            tabs={[
              { id: "perfil", label: "Perfil" },
              { id: "seguridad", label: "Seguridad" },
            ]}
            value={activeTab}
            onChange={setActiveTab}
          />
          <SubmoduleTabPanel tabsId="cuenta-tabs" tabId="perfil" activeTabId={activeTab}>
            <AccountSummary session={session} />
            {profile ? <ProfileSummary profile={profile} /> : null}
          </SubmoduleTabPanel>
          <SubmoduleTabPanel tabsId="cuenta-tabs" tabId="seguridad" activeTabId={activeTab}>
            <Box
              sx={{
                display: "grid",
                gridTemplateColumns: { xs: "1fr", md: "1fr 1fr" },
                gap: 2.5,
                alignItems: "start",
              }}
            >
              <EmailChangePanel onChanged={handleProfileChanged} />
              <PasswordChangePanel />
            </Box>
          </SubmoduleTabPanel>
        </>
      ) : null}
    </>
  );
}

export function CompanyPage() {
  const { data, loading, error, reload } = useDomainData(getCompany);
  const scales = data?.scales ?? [];
  const empty = !loading && !error && data === null;
  const [searchParams, setSearchParams] = useSearchParams();
  const activeTab = searchParams.get("tab") === "escalas" ? "escalas" : "datos";
  const setActiveTab = (tabId: string) => {
    const next = new URLSearchParams(searchParams);
    next.set("tab", tabId);
    setSearchParams(next, { replace: false });
  };
  return (
    <>
      <PageHeader
        title="Empresa"
        description="Datos de la empresa del tenant activo y sus escalas salariales; los valores provienen del servidor."
      />
      {data ? (
        <KpiRow
          items={[
            {
              label: "Escalas salariales",
              value: scales.length,
              detail: "Categorías configuradas",
            },
            {
              label: "Tramos totales",
              value: scales.reduce((sum, scale) => sum + Number(scale.bandCount), 0),
              detail: "Suma de bandas por categoría",
            },
          ]}
        />
      ) : null}
      <ReadOnlyBanner />
      <DataState loading={loading} error={error} empty={empty} />
      {empty ? <Hint>La empresa de este tenant todavía no está configurada.</Hint> : null}
      {data ? (
        <>
          <SubmoduleTabs
            id="empresa-tabs"
            tabs={[
              { id: "datos", label: "Datos" },
              { id: "escalas", label: "Escalas", badge: scales.length },
            ]}
            value={activeTab}
            onChange={setActiveTab}
          />
          <SubmoduleTabPanel tabsId="empresa-tabs" tabId="datos" activeTabId={activeTab}>
            <Section title="Datos de la empresa">
              <DetailList
                items={[
                  { label: "Nombre", value: data.name },
                  {
                    label: "Sectores",
                    value:
                      data.sectors.length > 0 ? data.sectors.join(", ") : "Sin sectores registrados",
                  },
                  {
                    label: "Productos y servicios",
                    value:
                      data.productServices.length > 0
                        ? data.productServices.join(", ")
                        : "Sin productos ni servicios registrados",
                  },
                ]}
              />
              <CompanyNamePanel profile={data} onChanged={reload} />
            </Section>
          </SubmoduleTabPanel>
          <SubmoduleTabPanel tabsId="empresa-tabs" tabId="escalas" activeTabId={activeTab}>
            <Section title="Escalas salariales">
              {scales.length > 0 ? (
                <TableContainer sx={{ mb: 2 }}>
                  <Table size="small">
                    <caption>
                      Escalas salariales configuradas para la empresa; tramos y rango de puntos
                      según el servidor.
                    </caption>
                    <TableHead>
                      <TableRow>
                        <TableCell component="th" scope="col">Categoría</TableCell>
                        <TableCell component="th" scope="col">Tramos</TableCell>
                        <TableCell component="th" scope="col">Desde</TableCell>
                        <TableCell component="th" scope="col">Hasta</TableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {scales.map((scale, index) => (
                        <TableRow key={`${scale.category}-${index}`}>
                          <TableCell component="th" scope="row">
                            {label(CATEGORY_LABELS, scale.category)}
                          </TableCell>
                          <TableCell>{String(scale.bandCount)}</TableCell>
                          <TableCell>{String(scale.fromPoints)}</TableCell>
                          <TableCell>{String(scale.toPoints)}</TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </TableContainer>
              ) : <Hint>No hay escalas salariales configuradas.</Hint>}
              <CompanyScalePanel profile={data} onChanged={reload} />
            </Section>
          </SubmoduleTabPanel>
        </>
      ) : null}
      <Hint>
        Limitación conocida: el alta de la empresa (onboarding) y la edición de sectores y productos
        y servicios siguen pendientes porque todavía no existe un comando <code>/api/v1</code> que
        los exponga. El nombre de la empresa y las escalas salariales ya se editan en esta pantalla.
      </Hint>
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
        actions={<UserAdminPanel onChanged={reload} />}
      />
      {rows.length > 0 ? (
        <KpiRow
          items={[
            {
              label: "Usuarios",
              value: rows.length,
              detail: `${rows.filter((user) => user.status === "Active").length} activos`,
            },
            {
              label: "Activos",
              value: rows.filter((user) => user.status === "Active").length,
              detail: "Con acceso vigente",
            },
            {
              label: "En prueba",
              value: rows.filter((user) => user.isTrial).length,
              detail: "Con vigencia de prueba",
            },
          ]}
        />
      ) : null}
      <ReadOnlyBanner />
      <DataState loading={loading} error={error} empty={!loading && !error && rows.length === 0} />
      {rows.length > 0 ? (
        <Section title="Usuarios del tenant">
          <TableContainer sx={{ mb: 2 }}>
            <Table size="small">
              <caption>
                Usuarios del tenant; esta pantalla no muestra contraseñas ni resúmenes de
                credenciales.
              </caption>
              <TableHead>
                <TableRow>
                  <TableCell component="th" scope="col">
                    Correo
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Rol
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Estado
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Prueba
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Fin de prueba
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Acciones
                  </TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {rows.map((row) => (
                  <TableRow key={String(row.id)}>
                    <TableCell component="th" scope="row">
                      {row.email}
                    </TableCell>
                    <TableCell>{label(ROLE_LABELS, row.role)}</TableCell>
                    <TableCell>
                      <StatusBadge
                        tone={row.status === "Active" ? "success" : "neutral"}
                        label={label(STATUS_LABELS, row.status)}
                      />
                    </TableCell>
                    <TableCell>{row.isTrial ? "Sí" : "No"}</TableCell>
                    <TableCell>{formatDate(row.trialEndsAtUtc)}</TableCell>
                    <TableCell>
                      <UserRowActions user={row} onChanged={reload} />
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        </Section>
      ) : null}
      <Hint>
        Limitación conocida: no hay comando <code>/api/v1</code> para restaurar una cuenta
        desactivada ni para ajustar la vigencia de la prueba. La desactivación no borra el usuario:
        le retira el acceso y conserva el registro para auditoría.
      </Hint>
    </>
  );
}

export function CatalogsPage() {
  const { data, loading, error, reload } = useDomainData(async () => {
    const [catalogs, links, glossary] = await Promise.all([
      getSharedCatalog(),
      getInterestLinks(),
      getGlossary(),
    ]);
    return { catalogs, links, glossary };
  }, []);
  const location = useLocation();
  const navigate = useNavigate();
  const activeTab = location.pathname === "/catalogos/glosario" ? "glosario" : "enlaces";
  useEffect(() => {
    if (location.pathname === "/catalogos") navigate("/catalogos/enlaces", { replace: true });
  }, [location.pathname, navigate]);
  const total =
    (data?.catalogs.length ?? 0) +
    (data?.links.length ?? 0) +
    (data?.glossary.length ?? 0);
  return (
    <>
      <PageHeader
        title="Catálogos"
        description="Catálogos compartidos de referencia, enlaces y glosario del tenant activo."
      />
      {data ? (
        <KpiRow
          items={[
            {
              label: "Catálogos compartidos",
              value: data.catalogs.length,
              detail: "Solo lectura",
            },
            {
              label: "Enlaces de interés",
              value: data.links.length,
              detail: `${data.links.filter((link) => link.isActive).length} activos`,
            },
            {
              label: "Glosario",
              value: data.glossary.length,
              detail: `${data.glossary.filter((entry) => entry.isActive).length} términos activos`,
            },
          ]}
        />
      ) : null}
      <ReadOnlyBanner />
      <DataState
        loading={loading}
        error={error}
        empty={!loading && !error && (data === null || total === 0)}
      />
      {data ? (
        <>
          <Section title="Catálogos compartidos">
            <TableContainer sx={{ mb: 2 }}>
              <Table size="small">
                <caption>
                  Catálogos compartidos de solo lectura que el tenant cliente puede consultar como
                  referencia; no se editan desde esta aplicación.
                </caption>
                <TableHead>
                  <TableRow>
                    <TableCell component="th" scope="col">
                      Tipo
                    </TableCell>
                    <TableCell component="th" scope="col">
                      Nombre
                    </TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {data.catalogs.map((item) => (
                    <TableRow key={String(item.id)}>
                      <TableCell>{catalogTypeLabel(item.catalogType)}</TableCell>
                      <TableCell component="th" scope="row">
                        {item.name}
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          </Section>
          <SubmoduleTabs
            id="catalogos-tabs"
            tabs={[
              { id: "enlaces", label: "Enlaces", badge: data.links.length },
              { id: "glosario", label: "Glosario", badge: data.glossary.length },
            ]}
            value={activeTab}
            syncSearchParam={false}
            onChange={(tabId) =>
              navigate(tabId === "glosario" ? "/catalogos/glosario" : "/catalogos/enlaces")
            }
          />
          <SubmoduleTabPanel tabsId="catalogos-tabs" tabId="enlaces" activeTabId={activeTab}>
            <Box sx={{ display: "flex", justifyContent: "flex-end", mb: 1.5 }}>
              <LinkCreatePanel onChanged={reload} />
            </Box>
            <Section title="Enlaces de interés">
              <TableContainer sx={{ mb: 2 }}>
                <Table size="small">
                  <caption>Enlaces del tenant, con acciones de edición y desactivación por fila.</caption>
                  <TableHead>
                    <TableRow>
                      <TableCell component="th" scope="col">Título</TableCell>
                      <TableCell component="th" scope="col">URL</TableCell>
                      <TableCell component="th" scope="col">Estado</TableCell>
                      <TableCell component="th" scope="col">Actualizado</TableCell>
                      <TableCell component="th" scope="col">Acciones</TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {data.links.map((link) => {
                      const href = safeHref(link.url);
                      return (
                        <TableRow key={String(link.id)}>
                          <TableCell component="th" scope="row">{link.title}</TableCell>
                          <TableCell>
                            {href ? <a href={href} rel="noreferrer noopener">{link.url}</a> : link.url}
                          </TableCell>
                          <TableCell>
                            <StatusBadge
                              tone={link.isActive ? "success" : "neutral"}
                              label={link.isActive ? "Activo" : "Inactivo"}
                            />
                          </TableCell>
                          <TableCell>{formatDate(link.updatedAt)}</TableCell>
                          <TableCell>
                            <LinkRowActions link={link} onChanged={reload} />
                          </TableCell>
                        </TableRow>
                      );
                    })}
                  </TableBody>
                </Table>
              </TableContainer>
              {data.links.length === 0 ? <p role="status">No hay enlaces registrados.</p> : null}
            </Section>
          </SubmoduleTabPanel>
          <SubmoduleTabPanel tabsId="catalogos-tabs" tabId="glosario" activeTabId={activeTab}>
            <Box sx={{ display: "flex", justifyContent: "flex-end", mb: 1.5 }}>
              <GlossaryCreatePanel onChanged={reload} />
            </Box>
            <Section title="Glosario">
              <TableContainer sx={{ mb: 2 }}>
                <Table size="small">
                  <caption>Términos y definiciones del tenant con acciones directas por fila.</caption>
                  <TableHead>
                    <TableRow>
                      <TableCell component="th" scope="col">Término</TableCell>
                      <TableCell component="th" scope="col">Definición</TableCell>
                      <TableCell component="th" scope="col">Estado</TableCell>
                      <TableCell component="th" scope="col">Acciones</TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {data.glossary.map((entry) => (
                      <TableRow key={String(entry.id)}>
                        <TableCell component="th" scope="row">{entry.term}</TableCell>
                        <TableCell>{entry.definition}</TableCell>
                        <TableCell>
                          <StatusBadge
                            tone={entry.isActive ? "success" : "neutral"}
                            label={entry.isActive ? "Activo" : "Inactivo"}
                          />
                        </TableCell>
                        <TableCell>
                          <GlossaryRowActions entry={entry} onChanged={reload} />
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </TableContainer>
              {data.glossary.length === 0 ? <p role="status">No hay términos registrados.</p> : null}
            </Section>
          </SubmoduleTabPanel>
        </>
      ) : null}
    </>
  );
}
