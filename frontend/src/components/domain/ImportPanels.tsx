import { useId, useRef, useState } from "react";

import {
  getBenefitsReport,
  getSlice2Report,
  importBenefits,
  importSlice2,
} from "../../api/commands";
import type { ImportReportCommand } from "../../api/commands";
import { useMutation } from "../../hooks/useMutation";
import { Banner } from "../Status";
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

const countFormatter = new Intl.NumberFormat("es-VE");

const dateFormatter = new Intl.DateTimeFormat("es-VE", {
  day: "2-digit",
  month: "2-digit",
  year: "numeric",
});

/** Display-only rendering of a server count; the value is never derived or recomputed here. */
function formatCount(value: number | string): string {
  return countFormatter.format(Number(value));
}

/** Display-only formatting of a server timestamp; an absent or unparsable value renders "—". */
function formatDate(value: string | null | undefined): string {
  if (!value) return "—";
  const parsed = new Date(value);
  return Number.isNaN(parsed.getTime()) ? "—" : dateFormatter.format(parsed);
}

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
    <button className="button" type="submit" disabled={pending} aria-busy={pending}>
      {pending ? "Importando…" : children}
    </button>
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
  const describedBy = [hint ? `${id}-hint` : null, error ? `${id}-error` : null]
    .filter(Boolean)
    .join(" ");
  return (
    <div className="field">
      <label className="field-label" htmlFor={id}>
        {label}
      </label>
      <p className="field-hint" id={`${id}-hint`}>
        {hint}
      </p>
      <input
        id={id}
        ref={inputRef}
        className="text-input"
        type="file"
        accept={accept}
        disabled={disabled}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy === "" ? undefined : describedBy}
      />
      {error ? (
        <p className="field-error" id={`${id}-error`} role="alert">
          {error}
        </p>
      ) : null}
    </div>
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
  const headingId = useId();
  return (
    <section className="panel" aria-labelledby={headingId} style={{ marginTop: "1rem" }}>
      <h3 className="panel-title" id={headingId}>
        {title}
      </h3>
      <dl>
        <dt>Filas de entrada</dt>
        <dd>{formatCount(report.inputRows)}</dd>
        <dt>Filas aceptadas</dt>
        <dd>{formatCount(report.acceptedRows)}</dd>
        <dt>Filas en cuarentena</dt>
        <dd>{formatCount(report.quarantinedRows)}</dd>
        <dt>Repetición idempotente</dt>
        <dd>{report.wasIdempotentReplay ? "sí" : "no"}</dd>
        <dt>Lote</dt>
        <dd>
          <code>{report.batchId}</code>
        </dd>
        <dt>Huella del archivo (SHA-256)</dt>
        <dd>
          <code>{report.inputSha256}</code>
        </dd>
        <dt>Completado</dt>
        <dd>{formatDate(report.completedAtUtc)}</dd>
      </dl>
      {report.byReason.length > 0 ? (
        <table className="data-table">
          <caption>
            Filas en cuarentena por motivo; el motivo lo decide el servidor y esta pantalla no lo
            reinterpreta.
          </caption>
          <thead>
            <tr>
              <th scope="col">Motivo</th>
              <th scope="col">Filas</th>
            </tr>
          </thead>
          <tbody>
            {report.byReason.map((row) => (
              <tr key={row.reason}>
                <th scope="row">{row.reason}</th>
                <td>{formatCount(row.count)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      ) : (
        <p role="status">Sin filas en cuarentena.</p>
      )}
      {showEntities && report.byEntity.length > 0 ? (
        <table className="data-table">
          <caption>
            Filas por entidad: las aceptadas quedan en las tablas de preparación y las demás en
            cuarentena.
          </caption>
          <thead>
            <tr>
              <th scope="col">Entidad</th>
              <th scope="col">Aceptadas</th>
              <th scope="col">En cuarentena</th>
            </tr>
          </thead>
          <tbody>
            {report.byEntity.map((row) => (
              <tr key={row.entityType}>
                <th scope="row">{row.entityType}</th>
                <td>{formatCount(row.accepted)}</td>
                <td>{formatCount(row.quarantined)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      ) : null}
    </section>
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
  const headingId = useId();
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
    setReport(result);
  }

  return (
    <section aria-labelledby={headingId} style={{ marginTop: "1.5rem" }}>
      <h3 id={headingId} className="panel-title">
        Consultar un lote por identificador · {scope}
      </h3>
      <p className="field-hint">
        Recupera el informe de un lote ya procesado, sin volver a subir el archivo. El identificador
        es el que devolvió la importación.
      </p>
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
    </section>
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
