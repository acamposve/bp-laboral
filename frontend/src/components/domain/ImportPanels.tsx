import { Hint } from "../ui/Text";
import { PanelCard } from "../ui/PanelCard";
import { Table, TableBody, TableCell, TableContainer, TableHead, TableRow } from "@mui/material";
import MuiTextField from "@mui/material/TextField";
import { useId, useRef, useState } from "react";

import { Button } from "../ui/Button";

import {
  getBenefitsReport,
  getSlice2Report,
  importBenefits,
  importSlice2,
} from "../../api/commands";
import type { ImportReportCommand } from "../../api/commands";
import { useMutation } from "../../hooks/useMutation";
import { formatCount, formatDate } from "../../lib/format";
import { Banner } from "../Status";
import { DetailList } from "../ui/DetailList";
import { TextField } from "../forms/Fields";
import { WritePanel } from "./Mutations";

import type { ReactNode, RefObject } from "react";

/**
 * F7 staged imports (Slice 2 structure and BEN-7/BEN-8 benefits). Neither pipeline is merged from
 * here: the upload only writes staging and quarantine rows, and merging into the live tables is a
 * separate authorized step that this screen never triggers. The browser only proves that a file was
 * picked — the format, the encoding, the headers and the whole validation belong to the server, so
 * no CSV is ever parsed locally and no production data or `Legacy/` file is read by the screen.
 */

function Feedback({ error, success }: { error: string | null; success: string | null }) {
  return (
    <>
      {error ? <Banner tone="error">{error}</Banner> : null}
      {success ? <Banner tone="info">{success}</Banner> : null}
    </>
  );
}

function SubmitButton({ pending, children }: { pending: boolean; children: ReactNode }) {
  return (
    <Button className="button" type="submit" disabled={pending} aria-busy={pending}>
      {pending ? "Importando…" : children}
    </Button>
  );
}

/**
 * File picker with the same accessibility contract as the controls of `forms/Fields.tsx`: an
 * explicit `<label for>`, the hint and the error referenced through `aria-describedby`, and the
 * visible error carrying `role="alert"`. It is uncontrolled on purpose — the picked `File` is read
 * from the input at submit time, so the browser only ever checks that something was selected and
 * never opens the file. Keeping it here (instead of the document panels) avoids a second copy.
 */
export function FileField({
  label,
  hint,
  accept,
  error,
  inputRef,
  disabled,
}: {
  label: string;
  hint: string;
  accept?: string;
  error?: string;
  inputRef: RefObject<HTMLInputElement | null>;
  disabled?: boolean;
}) {
  const id = useId();
  return (
    <MuiTextField
      id={id}
      label={label}
      type="file"
      fullWidth
      margin="dense"
      inputRef={inputRef}
      error={Boolean(error)}
      helperText={error ?? hint}
      disabled={disabled}
      slotProps={{
        inputLabel: { shrink: true },
        htmlInput: { accept, "aria-invalid": error ? true : undefined },
        formHelperText: error ? { role: "alert" } : {},
      }}
    />
  );
}

/**
 * Report the pipeline answered. Every number is rendered as the server sent it: the screen only
 * formats it for display. `byEntity` is shown only for the benefits pipeline, which distinguishes
 * staged rows from archived old-model rows.
 */
function ImportReportView({
  title,
  report,
  showEntities,
}: {
  title: string;
  report: ImportReportCommand;
  showEntities: boolean;
}) {
  return (
    <PanelCard title={title} headingComponent="h3">
      <DetailList
        items={[
          { label: "Filas de entrada", value: formatCount(report.inputRows) },
          { label: "Filas aceptadas", value: formatCount(report.acceptedRows) },
          { label: "Filas en cuarentena", value: formatCount(report.quarantinedRows) },
          { label: "Repetición idempotente", value: report.wasIdempotentReplay ? "sí" : "no" },
          { label: "Lote", value: <code>{report.batchId}</code> },
          {
            label: "Huella del archivo (SHA-256)",
            value: <code>{report.inputSha256}</code>,
          },
          { label: "Completado", value: formatDate(report.completedAtUtc) },
        ]}
      />
      {report.byReason.length > 0 ? (
        <TableContainer sx={{ mb: 2 }}>
          <Table size="small">
            <caption>
              Filas en cuarentena por motivo; el motivo lo decide el servidor y esta pantalla no lo
              reinterpreta.
            </caption>
            <TableHead>
              <TableRow>
                <TableCell component="th" scope="col">
                  Motivo
                </TableCell>
                <TableCell component="th" scope="col">
                  Filas
                </TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {report.byReason.map((row) => (
                <TableRow key={row.reason}>
                  <TableCell component="th" scope="row">
                    {row.reason}
                  </TableCell>
                  <TableCell>{formatCount(row.count)}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      ) : (
        <p role="status">Sin filas en cuarentena.</p>
      )}
      {showEntities && report.byEntity.length > 0 ? (
        <TableContainer sx={{ mb: 2 }}>
          <Table size="small">
            <caption>
              Filas por entidad: las aceptadas quedan en las tablas de preparación y las demás en
              cuarentena.
            </caption>
            <TableHead>
              <TableRow>
                <TableCell component="th" scope="col">
                  Entidad
                </TableCell>
                <TableCell component="th" scope="col">
                  Aceptadas
                </TableCell>
                <TableCell component="th" scope="col">
                  En cuarentena
                </TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {report.byEntity.map((row) => (
                <TableRow key={row.entityType}>
                  <TableCell component="th" scope="row">
                    {row.entityType}
                  </TableCell>
                  <TableCell>{formatCount(row.accepted)}</TableCell>
                  <TableCell>{formatCount(row.quarantined)}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      ) : null}
    </PanelCard>
  );
}

/**
 * Looks a previous batch up by its identifier (F8). The upload already answers with the report, so
 * this is how an operator reopens a batch after a reload without re-uploading the file. The client
 * only checks the shape of an identifier; whether the batch exists, and every number in it, comes
 * from the server.
 */
function ImportReportLookup({
  kind,
  scope,
  reportTitle,
  showEntities,
}: {
  kind: "slice2" | "benefits";
  /** Panel name, so the two lookup regions never share an accessible name (axe landmark-unique). */
  scope: string;
  reportTitle: string;
  showEntities: boolean;
}) {
  const mutation = useMutation();
  const [batchId, setBatchId] = useState("");
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [report, setReport] = useState<ImportReportCommand | null>(null);

  const lookup = kind === "slice2" ? getSlice2Report : getBenefitsReport;

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const value = batchId.trim();
    // Shape only: a GUID. The server decides whether the batch exists.
    if (
      !/^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/.test(value)
    ) {
      setFieldError("Escriba el identificador del lote con formato GUID.");
      return;
    }
    setFieldError(null);
    const result = await mutation.run(() => lookup(value), "Lote consultado.");
    // A failed lookup keeps the report already on screen: losing it would force the operator to
    // re-enter a valid identifier just to see what they were reading. The failure is announced by
    // the shared banner, so the retained report is never mistaken for the new answer.
    if (result) {
      setReport(result);
    }
  }

  return (
    <PanelCard
      title={`Consultar un lote por identificador · ${scope}`}
      headingComponent="h3"
      sx={{ mt: 3 }}
    >
      <Hint>
        Recupera el informe de un lote ya procesado, sin volver a subir el archivo. El identificador
        es el que devolvió la importación.
      </Hint>
      <form onSubmit={(event) => void submit(event)} noValidate>
        <TextField
          label="Identificador del lote (GUID)"
          value={batchId}
          onChange={setBatchId}
          hint="Por ejemplo 11111111-1111-4111-8111-111111111111."
          error={fieldError ?? undefined}
          disabled={mutation.pending}
        />
        <Feedback error={mutation.error} success={mutation.success} />
        <SubmitButton pending={mutation.pending}>Consultar lote</SubmitButton>
      </form>
      {report ? (
        <ImportReportView title={reportTitle} report={report} showEntities={showEntities} />
      ) : null}
    </PanelCard>
  );
}

export function Slice2ImportPanel() {
  const mutation = useMutation();
  const inputRef = useRef<HTMLInputElement>(null);
  const [report, setReport] = useState<ImportReportCommand | null>(null);
  const [fileError, setFileError] = useState<string | null>(null);

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    // The only client-side check is presence: a file was picked. Nothing about its content is read.
    const file = inputRef.current?.files?.[0] ?? null;
    if (file === null) {
      setFileError("Seleccione un archivo para importar.");
      return;
    }
    setFileError(null);
    const result = await mutation.run(() => importSlice2(file), "Importación Slice 2 procesada.");
    if (result) {
      setReport(result);
      if (inputRef.current) inputRef.current.value = "";
    }
  }

  return (
    <WritePanel
      title="Importación Slice 2 (estructura)"
      description="Importa el archivo Slice 2 a las tablas de preparación. La importación solo escribe filas de preparación y de cuarentena: fusionarlas en las tablas vivas es un paso autorizado aparte. La pantalla no lee datos de producción ni archivos de Legacy/ y no interpreta el CSV: el formato, la codificación y las cabeceras los decide el servidor."
      permission="PlatformManage"
    >
      <Feedback error={mutation.error} success={mutation.success} />
      <form onSubmit={(event) => void submit(event)} noValidate>
        <FileField
          label="Archivo Slice 2 (CSV)"
          hint="Un único archivo CSV. El servidor valida el formato, la codificación y las cabeceras; el navegador no lee el contenido."
          accept=".csv,text/csv"
          error={fileError ?? undefined}
          inputRef={inputRef}
          disabled={mutation.pending}
        />
        <SubmitButton pending={mutation.pending}>Importar Slice 2</SubmitButton>
      </form>
      {report ? (
        <ImportReportView
          title="Resultado de la importación Slice 2"
          report={report}
          showEntities={false}
        />
      ) : null}
      <ImportReportLookup
        kind="slice2"
        scope="Slice 2"
        reportTitle="Resultado del lote Slice 2 consultado"
        showEntities={false}
      />
    </WritePanel>
  );
}

export function BenefitsImportPanel() {
  const mutation = useMutation();
  const inputRef = useRef<HTMLInputElement>(null);
  const [report, setReport] = useState<ImportReportCommand | null>(null);
  const [fileError, setFileError] = useState<string | null>(null);

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const file = inputRef.current?.files?.[0] ?? null;
    if (file === null) {
      setFileError("Seleccione un archivo para importar.");
      return;
    }
    setFileError(null);
    const result = await mutation.run(
      () => importBenefits(file),
      "Importación de beneficios procesada.",
    );
    if (result) {
      setReport(result);
      if (inputRef.current) inputRef.current.value = "";
    }
  }

  return (
    <WritePanel
      title="Importación de beneficios (BEN-7/BEN-8)"
      description="Importa el archivo de beneficios a las tablas de preparación. La importación solo escribe filas de preparación y de cuarentena: fusionarlas en las tablas vivas es un paso autorizado aparte. La pantalla no lee datos de producción ni archivos de Legacy/ y no interpreta el CSV: el formato, la codificación y las cabeceras los decide el servidor."
      permission="PlatformManage"
    >
      <Feedback error={mutation.error} success={mutation.success} />
      <form onSubmit={(event) => void submit(event)} noValidate>
        <FileField
          label="Archivo de beneficios (CSV)"
          hint="Un único archivo CSV. El servidor valida el formato, la codificación y las cabeceras; el navegador no lee el contenido."
          accept=".csv,text/csv"
          error={fileError ?? undefined}
          inputRef={inputRef}
          disabled={mutation.pending}
        />
        <SubmitButton pending={mutation.pending}>Importar beneficios</SubmitButton>
      </form>
      {report ? (
        <ImportReportView
          title="Resultado de la importación de beneficios"
          report={report}
          showEntities
        />
      ) : null}
      <ImportReportLookup
        kind="benefits"
        scope="Beneficios"
        reportTitle="Resultado del lote de beneficios consultado"
        showEntities
      />
    </WritePanel>
  );
}
