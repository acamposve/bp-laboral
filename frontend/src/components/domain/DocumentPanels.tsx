import { Button } from "../ui/Button";
import { useRef, useState } from "react";

import { deactivateDocument, uploadDocument } from "../../api/commands";
import type { DocumentRow } from "../../api/workspace";
import { useMutation } from "../../hooks/useMutation";
import { Banner } from "../Status";
import { SelectField, parseIntInput } from "../forms/Fields";
import { FileField } from "./ImportPanels";
import { WritePanel } from "./Mutations";

import type { ReactNode } from "react";

/**
 * F7/T1-13 document write surfaces. The client never validates a file: the closed content-type
 * allowlist, the size limit, the content sniffing, the randomized stored name and the storage path
 * all belong to the server (`UploadPolicy` and the document store). The screen only forwards the
 * picked file and, for the download, a same-origin link to the content endpoint, so no blob URL is
 * ever built and the stored name or path is never exposed.
 */

function Feedback({ error, success }: { error: string | null; success: string | null }) {
  return (
    <>
      {error ? <Banner tone="error">{error}</Banner> : null}
      {success ? <Banner tone="info">{success}</Banner> : null}
    </>
  );
}

function SubmitButton({
  pending,
  secondary,
  busyLabel,
  children,
}: {
  pending: boolean;
  secondary?: boolean;
  busyLabel: string;
  children: ReactNode;
}) {
  return (
    <Button
      className={secondary ? "button button-secondary" : "button"}
      type="submit"
      disabled={pending}
      aria-busy={pending}
    >
      {pending ? busyLabel : children}
    </Button>
  );
}

export function UploadDocumentPanel({ onChanged }: { onChanged: () => void }) {
  const mutation = useMutation();
  const inputRef = useRef<HTMLInputElement>(null);
  const [fileError, setFileError] = useState<string | null>(null);

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    // Presence only: the file is never opened, parsed or sniffed in the browser.
    const file = inputRef.current?.files?.[0] ?? null;
    if (file === null) {
      setFileError("Seleccione un archivo para subir.");
      return;
    }
    setFileError(null);
    const uploaded = await mutation.run(
      () => uploadDocument(file),
      "Documento subido correctamente.",
    );
    if (uploaded) {
      if (inputRef.current) inputRef.current.value = "";
      onChanged();
    }
  }

  return (
    <WritePanel
      title="Carga de documentos"
      description="Carga un documento del tenant activo. Los tipos aceptados, el límite de tamaño y la comprobación del contenido los aplica el servidor, que además guarda el archivo con un nombre aleatorio: ni el nombre guardado ni la ruta de almacenamiento se muestran nunca en esta pantalla."
      permission="Documents.Update"
    >
      <Feedback error={mutation.error} success={mutation.success} />
      <form onSubmit={(event) => void submit(event)} noValidate>
        <FileField
          label="Archivo del documento"
          hint="Un único archivo. El servidor aplica su lista cerrada de tipos permitidos y su límite de tamaño; el navegador no lee el contenido."
          error={fileError ?? undefined}
          inputRef={inputRef}
          disabled={mutation.pending}
        />
        <SubmitButton pending={mutation.pending} busyLabel="Subiendo…">
          Subir documento
        </SubmitButton>
      </form>
    </WritePanel>
  );
}

export function DeactivateDocumentPanel({
  documents,
  onChanged,
}: {
  documents: DocumentRow[];
  onChanged: () => void;
}) {
  const mutation = useMutation();
  const [target, setTarget] = useState("");
  const [targetError, setTargetError] = useState<string | null>(null);

  const activeDocuments = documents.filter((document) => document.isActive);

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const documentId = parseIntInput(target);
    if (documentId === null) {
      setTargetError("Seleccione un documento activo para desactivar.");
      return;
    }
    setTargetError(null);
    // The command answers 204 with no body, so success is the absence of an error.
    const deactivated = await mutation.run(async () => {
      await deactivateDocument(documentId);
      return true;
    }, "Documento desactivado.");
    if (deactivated) {
      setTarget("");
      onChanged();
    }
  }

  return (
    <WritePanel
      title="Desactivación de documentos"
      description="La desactivación retira el documento de la lista activa y conserva el registro para auditoría; el archivo almacenado sigue siendo del servidor y esta pantalla no lo toca."
      permission="Documents.Update"
    >
      <Feedback error={mutation.error} success={mutation.success} />
      <form onSubmit={(event) => void submit(event)} noValidate>
        <SelectField
          label="Documento a desactivar"
          hint="Solo se ofrecen los documentos activos del tenant."
          value={target}
          onChange={setTarget}
          options={[
            { value: "", label: "Seleccione un documento activo" },
            ...activeDocuments.map((document) => ({
              value: String(document.id),
              label: document.originalName,
            })),
          ]}
          error={targetError ?? undefined}
          disabled={mutation.pending || activeDocuments.length === 0}
        />
        <SubmitButton pending={mutation.pending} secondary busyLabel="Desactivando…">
          Desactivar documento
        </SubmitButton>
      </form>
    </WritePanel>
  );
}
