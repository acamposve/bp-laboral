import Box from "@mui/material/Box";
import { useState } from "react";

import {
  createGlossaryEntry,
  createInterestLink,
  deactivateGlossaryEntry,
  deactivateInterestLink,
  updateGlossaryEntry,
  updateInterestLink,
} from "../../api/commands";
import type { GlossaryEntryRow, InterestLinkRow } from "../../api/workspace";
import { useMutation } from "../../hooks/useMutation";
import { canWrite } from "../../session/access";
import { useSession } from "../../session/SessionContext";
import { FieldError } from "../ui/Text";
import { Button } from "../ui/Button";
import { FormDrawer } from "../ui/FormDrawer";
import { MutationFeedback } from "../ui/MutationFeedback";
import { TextAreaField, TextField } from "../forms/Fields";

export function LinkCreatePanel({ onChanged }: { onChanged: () => void }) {
  const { session } = useSession();
  const mutation = useMutation();
  const [open, setOpen] = useState(false);
  const [title, setTitle] = useState("");
  const [url, setUrl] = useState("");
  const [fieldError, setFieldError] = useState<string | null>(null);

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const payload = { title: title.trim(), url: url.trim() };
    if (!payload.title || !payload.url) {
      setFieldError(!payload.title ? "Indique el título del enlace." : "Indique la dirección del enlace.");
      return;
    }
    setFieldError(null);
    const created = await mutation.run(() => createInterestLink(payload), "Enlace creado.");
    if (created) {
      setTitle("");
      setUrl("");
      onChanged();
    }
  }

  return (
    <>
      {canWrite(session, "Links.Update") ? (
        <Button className="button" type="button" onClick={() => setOpen(true)}>
          + Nuevo enlace
        </Button>
      ) : null}
      <FormDrawer
        open={open}
        title="Nuevo enlace de interés"
        onClose={() => setOpen(false)}
        onSubmit={(event) => void submit(event)}
        pending={mutation.pending}
        saveLabel="Crear enlace"
        error={mutation.error}
        success={mutation.success}
      >
        <TextField
          label="Título del enlace"
          value={title}
          onChange={setTitle}
          required
          maxLength={200}
          disabled={mutation.pending}
        />
        <TextField
          label="URL del enlace"
          value={url}
          onChange={setUrl}
          required
          maxLength={500}
          disabled={mutation.pending}
        />
        {fieldError ? <FieldError role="alert">{fieldError}</FieldError> : null}
      </FormDrawer>
    </>
  );
}

export function LinkRowActions({
  link,
  onChanged,
}: {
  link: InterestLinkRow;
  onChanged: () => void;
}) {
  const { session } = useSession();
  const mutation = useMutation();
  const [open, setOpen] = useState(false);
  const [title, setTitle] = useState(link.title);
  const [url, setUrl] = useState(link.url);
  const [fieldError, setFieldError] = useState<string | null>(null);
  const allowed = canWrite(session, "Links.Update");

  function openEditor() {
    setTitle(link.title);
    setUrl(link.url);
    setFieldError(null);
    setOpen(true);
  }

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const payload = { title: title.trim(), url: url.trim() };
    if (!payload.title || !payload.url) {
      setFieldError(!payload.title ? "Indique el título del enlace." : "Indique la dirección del enlace.");
      return;
    }
    setFieldError(null);
    const updated = await mutation.run(
      () => updateInterestLink(Number(link.id), payload),
      "Enlace actualizado.",
    );
    if (updated) onChanged();
  }

  async function deactivate() {
    const changed = await mutation.run(async () => {
      await deactivateInterestLink(Number(link.id));
      return true;
    }, "Enlace desactivado.");
    if (changed) onChanged();
  }

  if (!allowed) return null;
  return (
    <>
      <Box sx={{ display: "flex", gap: 1, flexWrap: "wrap" }}>
        <Button className="button button-secondary" type="button" onClick={openEditor}>
          Editar
        </Button>
        {link.isActive ? (
          <Button
            className="button button-secondary"
            type="button"
            disabled={mutation.pending}
            onClick={() => void deactivate()}
          >
            Desactivar
          </Button>
        ) : null}
        <MutationFeedback error={mutation.error} success={mutation.success} />
      </Box>
      <FormDrawer
        open={open}
        title={`Editar enlace · ${link.title}`}
        onClose={() => setOpen(false)}
        onSubmit={(event) => void submit(event)}
        pending={mutation.pending}
        saveLabel="Guardar enlace"
        error={mutation.error}
        success={mutation.success}
      >
        <TextField
          label="Título del enlace"
          value={title}
          onChange={setTitle}
          required
          maxLength={200}
          disabled={mutation.pending}
        />
        <TextField
          label="URL del enlace"
          value={url}
          onChange={setUrl}
          required
          maxLength={500}
          disabled={mutation.pending}
        />
        {fieldError ? <FieldError role="alert">{fieldError}</FieldError> : null}
      </FormDrawer>
    </>
  );
}

export function GlossaryCreatePanel({ onChanged }: { onChanged: () => void }) {
  const { session } = useSession();
  const mutation = useMutation();
  const [open, setOpen] = useState(false);
  const [term, setTerm] = useState("");
  const [definition, setDefinition] = useState("");
  const [fieldError, setFieldError] = useState<string | null>(null);

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const payload = { term: term.trim(), definition: definition.trim() };
    if (!payload.term || !payload.definition) {
      setFieldError(
        !payload.term ? "Indique el término del glosario." : "Indique la definición del término.",
      );
      return;
    }
    setFieldError(null);
    const created = await mutation.run(
      () => createGlossaryEntry(payload),
      "Término agregado al glosario.",
    );
    if (created) {
      setTerm("");
      setDefinition("");
      onChanged();
    }
  }

  return (
    <>
      {canWrite(session, "Glossary.Update") ? (
        <Button className="button" type="button" onClick={() => setOpen(true)}>
          + Agregar término
        </Button>
      ) : null}
      <FormDrawer
        open={open}
        title="Nuevo término del glosario"
        onClose={() => setOpen(false)}
        onSubmit={(event) => void submit(event)}
        pending={mutation.pending}
        saveLabel="Agregar término"
        error={mutation.error}
        success={mutation.success}
      >
        <TextField
          label="Término"
          value={term}
          onChange={setTerm}
          required
          maxLength={200}
          disabled={mutation.pending}
        />
        <TextAreaField
          label="Definición"
          value={definition}
          onChange={setDefinition}
          required
          maxLength={2000}
          rows={4}
          disabled={mutation.pending}
        />
        {fieldError ? <FieldError role="alert">{fieldError}</FieldError> : null}
      </FormDrawer>
    </>
  );
}

export function GlossaryRowActions({
  entry,
  onChanged,
}: {
  entry: GlossaryEntryRow;
  onChanged: () => void;
}) {
  const { session } = useSession();
  const mutation = useMutation();
  const [open, setOpen] = useState(false);
  const [term, setTerm] = useState(entry.term);
  const [definition, setDefinition] = useState(entry.definition);
  const [fieldError, setFieldError] = useState<string | null>(null);
  const allowed = canWrite(session, "Glossary.Update");

  function openEditor() {
    setTerm(entry.term);
    setDefinition(entry.definition);
    setFieldError(null);
    setOpen(true);
  }

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const payload = { term: term.trim(), definition: definition.trim() };
    if (!payload.term || !payload.definition) {
      setFieldError(
        !payload.term ? "Indique el término del glosario." : "Indique la definición del término.",
      );
      return;
    }
    setFieldError(null);
    const updated = await mutation.run(
      () => updateGlossaryEntry(Number(entry.id), payload),
      "Término actualizado.",
    );
    if (updated) onChanged();
  }

  async function deactivate() {
    const changed = await mutation.run(async () => {
      await deactivateGlossaryEntry(Number(entry.id));
      return true;
    }, "Término desactivado.");
    if (changed) onChanged();
  }

  if (!allowed) return null;
  return (
    <>
      <Box sx={{ display: "flex", gap: 1, flexWrap: "wrap" }}>
        <Button className="button button-secondary" type="button" onClick={openEditor}>
          Editar
        </Button>
        {entry.isActive ? (
          <Button
            className="button button-secondary"
            type="button"
            disabled={mutation.pending}
            onClick={() => void deactivate()}
          >
            Desactivar
          </Button>
        ) : null}
        <MutationFeedback error={mutation.error} success={mutation.success} />
      </Box>
      <FormDrawer
        open={open}
        title={`Editar término · ${entry.term}`}
        onClose={() => setOpen(false)}
        onSubmit={(event) => void submit(event)}
        pending={mutation.pending}
        saveLabel="Guardar término"
        error={mutation.error}
        success={mutation.success}
      >
        <TextField
          label="Término"
          value={term}
          onChange={setTerm}
          required
          maxLength={200}
          disabled={mutation.pending}
        />
        <TextAreaField
          label="Definición"
          value={definition}
          onChange={setDefinition}
          required
          maxLength={2000}
          rows={4}
          disabled={mutation.pending}
        />
        {fieldError ? <FieldError role="alert">{fieldError}</FieldError> : null}
      </FormDrawer>
    </>
  );
}
