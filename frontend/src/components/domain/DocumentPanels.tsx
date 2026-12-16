import { useRef, useState } from "react";

import { deactivateDocument, uploadDocument } from "../../api/commands";
import type { DocumentRow } from "../../api/workspace";
import { useMutation } from "../../hooks/useMutation";
import { canWrite } from "../../session/access";
import { useSession } from "../../session/SessionContext";
import { Button } from "../ui/Button";
import { Hint } from "../ui/Text";
import { FormDrawer } from "../ui/FormDrawer";
import { MutationFeedback } from "../ui/MutationFeedback";
import { FileField } from "./ImportPanels";

export function UploadDocumentPanel({ onChanged }: { onChanged: () => void }) {
  const { session } = useSession();
  const mutation = useMutation();
  const inputRef = useRef<HTMLInputElement>(null);
  const [open, setOpen] = useState(false);
  const [fileError, setFileError] = useState<string | null>(null);

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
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
    <>
      {canWrite(session, "Documents.Update") ? (
        <Button className="button" type="button" onClick={() => setOpen(true)}>
          + Subir documento
        </Button>
      ) : null}
      <FormDrawer
        open={open}
        title="Subir documento"
        onClose={() => setOpen(false)}
        onSubmit={(event) => void submit(event)}
        pending={mutation.pending}
        saveLabel="Subir documento"
        error={mutation.error}
        success={mutation.success}
      >
        <Hint>
          El servidor valida el tipo y el tamaño y asigna un nombre seguro. El navegador no abre ni
          procesa el archivo.
        </Hint>
        <FileField
          label="Archivo del documento"
          hint="Seleccione un único archivo."
          inputRef={inputRef}
          error={fileError ?? undefined}
          disabled={mutation.pending}
        />
      </FormDrawer>
    </>
  );
}

export function DocumentRowActions({
  document,
  onChanged,
}: {
  document: DocumentRow;
  onChanged: () => void;
}) {
  const { session } = useSession();
  const mutation = useMutation();
  const [open, setOpen] = useState(false);

  if (!canWrite(session, "Documents.Update") || !document.isActive) return null;

  async function submit() {
    const changed = await mutation.run(async () => {
      await deactivateDocument(Number(document.id));
      return true;
    }, "Documento desactivado.");
    if (changed) {
      setOpen(false);
      onChanged();
    }
  }

  return (
    <>
      <Button
        className="button button-secondary"
        type="button"
        onClick={() => setOpen(true)}
      >
        Desactivar
      </Button>
      {!open ? <MutationFeedback error={mutation.error} success={mutation.success} /> : null}
      <FormDrawer
        open={open}
        title={`Desactivar documento · ${document.originalName}`}
        onClose={() => setOpen(false)}
        onSubmit={(event) => {
          event.preventDefault();
          void submit();
        }}
        pending={mutation.pending}
        saveLabel="Confirmar desactivación"
        error={mutation.error}
        success={mutation.success}
      >
        <Hint>
          El documento dejará de aparecer como activo. El registro y el archivo se conservan para
          auditoría.
        </Hint>
      </FormDrawer>
    </>
  );
}
