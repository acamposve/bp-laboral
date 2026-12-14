import { Hint } from "../components/ui/Text";
import { Banner, Loading } from "../components/Status";
import { PageHeader, useDomainData } from "../components/domain/DomainUI";
import { ReferenceDataPanel } from "../components/domain/ReferenceDataPanel";
import { getReferenceCatalog, getReferenceCatalogTypes } from "../api/commands";
import { useSession } from "../session/SessionContext";

/**
 * R-83 reference data screen, which replaces the retired Razor page.
 *
 * `ReferenceData.Read` and `ReferenceData.Manage` are `PlatformAdminOnly`: the server authorizes
 * them by the `PlatformAdmin` role and never emits them as permission claims, so the gate reads
 * `session.tenant.isPlatformAdmin` (see `session/access.ts`). A session without the role sees an
 * explanation and no control at all, and the read is not even attempted. The SPA gate is UX only;
 * the server rejects the request anyway.
 */
export function ReferenceDataPage() {
  const { session, loading } = useSession();
  const isPlatformAdmin = session?.tenant.isPlatformAdmin === true;
  const {
    data,
    loading: catalogLoading,
    error,
    reload,
  } = useDomainData(
    () => (isPlatformAdmin ? getReferenceCatalog() : Promise.resolve(null)),
    [isPlatformAdmin],
  );
  const {
    data: catalogTypes,
    loading: typesLoading,
    error: typesError,
  } = useDomainData(
    () => (isPlatformAdmin ? getReferenceCatalogTypes() : Promise.resolve(null)),
    [isPlatformAdmin],
  );

  return (
    <>
      <PageHeader
        title="Datos de referencia"
        description="Administración de los catálogos compartidos de referencia de la plataforma: alta, renombrado, activación y desactivación."
      />
      {loading ? <Loading label="Cargando la sesión…" /> : null}
      {!loading && !session ? (
        <p role="status">
          No hay una sesión iniciada. Inicie sesión con una cuenta de administrador de plataforma
          para administrar los catálogos de referencia.
        </p>
      ) : null}
      {!loading && session && !isPlatformAdmin ? (
        <>
          <Banner tone="warn">
            Esta pantalla solo está disponible para el rol de administrador de plataforma. Su sesión
            no lo incluye, así que no se ofrece ningún control de administración de catálogos.
          </Banner>
          <Hint>
            La política del servidor autoriza estos catálogos únicamente al administrador de
            plataforma del tenant de referencia; el resto de roles los consulta como datos de solo
            lectura desde las pantallas que los usan.
          </Hint>
        </>
      ) : null}
      {isPlatformAdmin ? (
        <>
          {catalogLoading && data === null ? <Loading label="Cargando catálogos…" /> : null}
          {error ? <Banner tone="error">{error}</Banner> : null}
          {data ? (
            <ReferenceDataPanel
              items={data.items}
              types={catalogTypes?.items ?? []}
              typesLoading={typesLoading}
              typesError={typesError}
              onChanged={reload}
            />
          ) : null}
        </>
      ) : null}
    </>
  );
}
