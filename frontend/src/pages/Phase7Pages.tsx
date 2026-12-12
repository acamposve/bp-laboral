import { getDocuments, getOnboardingOptions } from "../api/workspace";
import { DataState, PageHeader, Section, useDomainData } from "../components/domain/DomainUI";
import { DeactivateDocumentPanel, UploadDocumentPanel } from "../components/domain/DocumentPanels";
import { BenefitsImportPanel, Slice2ImportPanel } from "../components/domain/ImportPanels";
import { OnboardingPanel } from "../components/domain/OnboardingPanel";

/**
 * F7 screens: company onboarding, the two staged imports and the document section. Every screen
 * renders server data unchanged — the SPA formats dates and byte counts for display and never
 * derives a report number, a size or a status.
 */

const dateFormatter = new Intl.DateTimeFormat("es-VE", {
  day: "2-digit",
  month: "2-digit",
  year: "numeric",
});

const byteFormatter = new Intl.NumberFormat("es-VE");

/** Display-only formatting of a server timestamp; an absent or unparsable value renders "—". */
function formatDate(value: string | null | undefined): string {
  if (!value) return "—";
  const parsed = new Date(value);
  return Number.isNaN(parsed.getTime()) ? "—" : dateFormatter.format(parsed);
}

/** Display-only formatting of a server byte count; the unit is appended, never derived. */
function formatBytes(value: number | string): string {
  return `${byteFormatter.format(Number(value))} B`;
}

/** `/empresa/onboarding`: alta de la empresa del tenant en un único paso transaccional. */
export function OnboardingPage() {
  const { data, loading, error } = useDomainData(getOnboardingOptions);
  const catalogsEmpty =
    data !== null && (data.sectors.length === 0 || data.productServices.length === 0);
  return (
    <>
      <PageHeader
        title="Configuración inicial de la empresa"
        description="Alta de la empresa del tenant activo. El sector y el producto o servicio se eligen de los catálogos compartidos que expone el servidor."
      />
      <DataState loading={loading} error={error} empty={false} />
      {catalogsEmpty ? (
        <p role="status">
          El catálogo compartido no ofrece sectores o productos y servicios, así que la empresa no
          se puede configurar desde esta pantalla. El servidor rechaza una elección vacía.
        </p>
      ) : null}
      {data !== null && !catalogsEmpty ? <OnboardingPanel options={data} /> : null}
    </>
  );
}

/** `/importaciones`: las dos tuberías de importación por etapas (Slice 2 y beneficios). */
export function ImportsPage() {
  return (
    <>
      <PageHeader
        title="Importaciones"
        description="Carga de archivos a las tablas de preparación de cada tubería. Ninguna importación escribe las tablas vivas ni lee datos de producción o archivos de Legacy/."
      />
      <Slice2ImportPanel />
      <BenefitsImportPanel />
    </>
  );
}

/** `/documentos`: documentos del tenant, su descarga y las dos mutaciones autorizadas. */
export function DocumentsPage() {
  const { data, loading, error, reload } = useDomainData(getDocuments);
  const rows = data ?? [];
  return (
    <>
      <PageHeader
        title="Documentos"
        description="Documentos cargados en el tenant activo. El tamaño, el tipo y la fecha los informa el servidor; el nombre guardado y la ruta de almacenamiento nunca se exponen."
      />
      <DataState loading={loading} error={error} empty={false} />
      {!loading && !error && rows.length === 0 ? (
        <p role="status">No hay documentos cargados en el tenant activo.</p>
      ) : null}
      {rows.length > 0 ? (
        <Section title="Documentos del tenant">
          <table className="data-table">
            <caption>
              Documentos del tenant activo. La descarga apunta al extremo de contenido del servidor
              en el mismo origen, de modo que la cookie de sesión viaja con la petición.
            </caption>
            <thead>
              <tr>
                <th scope="col">Nombre</th>
                <th scope="col">Tipo</th>
                <th scope="col">Tamaño</th>
                <th scope="col">Cargado</th>
                <th scope="col">Estado</th>
                <th scope="col">Descarga</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((row) => (
                <tr key={String(row.id)}>
                  <th scope="row">{row.originalName}</th>
                  <td>{row.contentType}</td>
                  <td>{formatBytes(row.sizeBytes)}</td>
                  <td>{formatDate(row.uploadedAtUtc)}</td>
                  <td>{row.isActive ? "Activo" : "Inactivo"}</td>
                  <td>
                    <a href={`/api/v1/catalogs/documents/${String(row.id)}/content`}>
                      Descargar {row.originalName}
                    </a>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </Section>
      ) : null}
      <UploadDocumentPanel onChanged={reload} />
      <DeactivateDocumentPanel documents={rows} onChanged={reload} />
    </>
  );
}
