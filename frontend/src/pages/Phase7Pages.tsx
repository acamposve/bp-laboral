import { useSearchParams } from "react-router";
import { useState } from "react";
import { Table, TableBody, TableCell, TableContainer, TableHead, TableRow } from "@mui/material";
import { getDocuments, getOnboardingOptions } from "../api/workspace";
import { DataState, PageHeader, Section, useDomainData } from "../components/domain/DomainUI";
import { MutationFeedback } from "../components/ui/MutationFeedback";
import { ReadOnlyBanner } from "../components/ui/ReadOnlyBanner";
import { StatusBadge } from "../components/ui/StatusBadge";
import { DocumentRowActions, UploadDocumentPanel } from "../components/domain/DocumentPanels";
import { BenefitsImportPanel, Slice2ImportPanel } from "../components/domain/ImportPanels";
import { OnboardingPanel } from "../components/domain/OnboardingPanel";
import { formatBytes, formatDate } from "../lib/format";
import { SubmoduleTabPanel, SubmoduleTabs } from "../components/ui/SubmoduleTabs";

/**
 * F7 screens: company onboarding, the two staged imports and the document section. Every screen
 * renders server data unchanged — the SPA formats dates and byte counts for display and never
 * derives a report number, a size or a status.
 */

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
  const [searchParams, setSearchParams] = useSearchParams();
  const activeTab = searchParams.get("tab") === "beneficios" ? "beneficios" : "slice2";
  return (
    <>
      <PageHeader
        title="Importaciones"
        description="Carga de archivos a las tablas de preparación de cada tubería. Ninguna importación escribe las tablas vivas ni lee datos de producción o archivos de Legacy/."
      />
      <SubmoduleTabs
        id="imports-tabs"
        tabs={[
          { id: "slice2", label: "Slice 2" },
          { id: "beneficios", label: "Beneficios" },
        ]}
        value={activeTab}
        syncSearchParam={false}
        onChange={(tabId) => {
          const next = new URLSearchParams(searchParams);
          next.set("tab", tabId);
          setSearchParams(next);
        }}
      />
      <SubmoduleTabPanel
        tabsId="imports-tabs"
        tabId="slice2"
        activeTabId={activeTab}
        keepMounted
      >
        <Slice2ImportPanel />
      </SubmoduleTabPanel>
      <SubmoduleTabPanel
        tabsId="imports-tabs"
        tabId="beneficios"
        activeTabId={activeTab}
        keepMounted
      >
        <BenefitsImportPanel />
      </SubmoduleTabPanel>
    </>
  );
}

/** `/documentos`: documentos del tenant, su descarga y las dos mutaciones autorizadas. */
export function DocumentsPage() {
  const { data, loading, error, reload } = useDomainData(getDocuments);
  const [deactivationSuccess, setDeactivationSuccess] = useState<string | null>(null);
  const rows = data ?? [];
  return (
    <>
      <PageHeader
        title="Documentos"
        description="Documentos cargados en el tenant activo. El tamaño, el tipo y la fecha los informa el servidor; el nombre guardado y la ruta de almacenamiento nunca se exponen."
        actions={<UploadDocumentPanel onChanged={reload} />}
      />
      <ReadOnlyBanner />
      <MutationFeedback error={null} success={deactivationSuccess} />
      <DataState loading={loading} error={error} empty={false} />
      {!loading && !error && rows.length === 0 ? (
        <p role="status">No hay documentos cargados en el tenant activo.</p>
      ) : null}
      {!loading && !error ? (
        <Section title="Documentos del tenant">
          <TableContainer sx={{ mb: 2 }}>
            <Table size="small">
              <caption>
                Documentos del tenant activo. La descarga apunta al extremo de contenido del
                servidor en el mismo origen, de modo que la cookie de sesión viaja con la petición.
              </caption>
              <TableHead>
                <TableRow>
                  <TableCell component="th" scope="col">
                    Nombre
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Tipo
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Tamaño
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Cargado
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Estado
                  </TableCell>
                  <TableCell component="th" scope="col">
                    Descarga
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
                      {row.originalName}
                    </TableCell>
                    <TableCell>{row.contentType}</TableCell>
                    <TableCell>{formatBytes(row.sizeBytes)}</TableCell>
                    <TableCell>{formatDate(row.uploadedAtUtc)}</TableCell>
                    <TableCell>
                      <StatusBadge
                        tone={row.isActive ? "success" : "neutral"}
                        label={row.isActive ? "Activo" : "Inactivo"}
                      />
                    </TableCell>
                    <TableCell>
                      <a href={`/api/v1/catalogs/documents/${String(row.id)}/content`}>
                        Descargar {row.originalName}
                      </a>
                    </TableCell>
                    <TableCell>
                      <DocumentRowActions
                        document={row}
                        onChanged={() => {
                          setDeactivationSuccess("Documento desactivado.");
                          reload();
                        }}
                      />
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        </Section>
      ) : null}
    </>
  );
}
