import Box from "@mui/material/Box";
import { FieldError, Hint, Legend } from "../ui/Text";
import { Button } from "../ui/Button";
import { Table, TableBody, TableCell, TableContainer, TableHead, TableRow } from "@mui/material";
import { useState } from "react";

import {
  activateReferenceCatalogItem,
  createReferenceCatalog,
  deactivateReferenceCatalogItem,
  renameReferenceCatalog,
} from "../../api/commands";
import type { ReferenceCatalogItem } from "../../api/commands";
import { useMutation } from "../../hooks/useMutation";
import { catalogTypeLabel } from "../../lib/format";
import { Banner } from "../Status";
import { CheckboxField, SelectField, TextField } from "../forms/Fields";

import { PanelCard } from "../ui/PanelCard";

import type { ReactNode } from "react";

/**
 * R-83 shared reference catalog administration for the platform administrator.
 *
 * The list is the server read model: every mutation reloads it through `onChanged` and the screen
 * never computes the next state locally. The filter offers the types observed in the current rows;
 * the create form is fed from the dedicated `GET /reference-data/types` read, so the first record of
 * an empty catalog can still be created and the client never invents a type. If that read fails,
 * the shared error banner explains it and the create form stays disabled.
 */

function Feedback({ error, success }: { error: string | null; success: string | null }) {
  return (
    <>
      {error ? <Banner tone="error">{error}</Banner> : null}
      {success ? <Banner tone="info">{success}</Banner> : null}
    </>
  );
}

function RowButton({
  onClick,
  disabled,
  label,
  children,
}: {
  onClick: () => void;
  disabled: boolean;
  label: string;
  children: ReactNode;
}) {
  return (
    <Button
      className="button button-secondary"
      type="button"
      aria-label={label}
      disabled={disabled}
      onClick={onClick}
    >
      {children}
    </Button>
  );
}

export function ReferenceDataPanel({
  items,
  types,
  typesLoading,
  typesError,
  onChanged,
}: {
  items: ReferenceCatalogItem[];
  /** Catalog type names the write endpoints accept, as returned by the server. */
  types: string[];
  typesLoading: boolean;
  typesError: string | null;
  onChanged: () => void;
}) {
  const mutation = useMutation();

  const [filter, setFilter] = useState("");
  const [newType, setNewType] = useState("");
  const [newName, setNewName] = useState("");
  const [isShared, setIsShared] = useState(false);
  const [createError, setCreateError] = useState<string | null>(null);

  const [renamingId, setRenamingId] = useState<string | null>(null);
  const [renameName, setRenameName] = useState("");
  const [renameError, setRenameError] = useState<string | null>(null);

  // Filter options observed in the current rows; the create form uses the server's type catalog.
  const observedTypes = Array.from(new Set(items.map((item) => item.catalogType))).sort((a, b) =>
    catalogTypeLabel(a).localeCompare(catalogTypeLabel(b), "es"),
  );
  const canCreate = types.length > 0 && typesError === null && !typesLoading;
  const visibleItems = filter === "" ? items : items.filter((item) => item.catalogType === filter);

  function startRename(item: ReferenceCatalogItem) {
    setRenamingId(String(item.id));
    setRenameName(item.name);
    setRenameError(null);
    mutation.reset();
  }

  function cancelRename() {
    setRenamingId(null);
    setRenameName("");
    setRenameError(null);
  }

  async function submitCreate(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canCreate) {
      setCreateError(
        "La lista de tipos del servidor no está disponible; el alta está deshabilitada.",
      );
      return;
    }
    if (newType === "") {
      setCreateError("Seleccione un tipo de catálogo.");
      return;
    }
    if (newName.trim().length === 0) {
      setCreateError("Escriba el nombre del registro.");
      return;
    }
    setCreateError(null);
    const created = await mutation.run(
      () => createReferenceCatalog({ catalogType: newType, name: newName.trim(), isShared }),
      "Registro del catálogo creado.",
    );
    if (created) {
      setNewName("");
      setIsShared(false);
      onChanged();
    }
  }

  async function submitRename(event: React.FormEvent<HTMLFormElement>, item: ReferenceCatalogItem) {
    event.preventDefault();
    const name = renameName.trim();
    if (name.length === 0) {
      setRenameError("El nombre no puede estar vacío.");
      return;
    }
    setRenameError(null);
    const saved = await mutation.run(
      () => renameReferenceCatalog(Number(item.id), name),
      "Registro renombrado.",
    );
    if (saved) {
      setRenamingId(null);
      setRenameName("");
      onChanged();
    }
  }

  async function toggle(item: ReferenceCatalogItem) {
    const id = Number(item.id);
    const result = item.isActive
      ? await mutation.run(() => deactivateReferenceCatalogItem(id), "Registro desactivado.")
      : await mutation.run(() => activateReferenceCatalogItem(id), "Registro activado.");
    if (result) onChanged();
  }

  return (
    <PanelCard title="Catálogo compartido de referencia">
      <Hint>
        Los registros pertenecen al tenant de referencia de la plataforma y los entrega el servidor.
        Cada acción se autoriza y valida en el servidor; después de cada cambio la lista se vuelve a
        leer del servidor.
      </Hint>
      <Feedback error={mutation.error} success={mutation.success} />

      <SelectField
        label="Filtrar por tipo de catálogo"
        hint={
          observedTypes.length === 0
            ? "El catálogo no tiene registros todavía, así que no hay tipos que ofrecer."
            : "Los tipos son los que devolvió el servidor para este catálogo."
        }
        value={filter}
        onChange={setFilter}
        options={[
          { value: "", label: "Todos los tipos" },
          ...observedTypes.map((type) => ({ value: type, label: catalogTypeLabel(type) })),
        ]}
        disabled={mutation.pending}
      />

      <TableContainer sx={{ mb: 2 }}>
        <Table size="small" aria-busy={mutation.pending}>
          <caption>
            Registros del catálogo compartido: nombre, tipo, compartición entre tenants y estado.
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
                Compartido
              </TableCell>
              <TableCell component="th" scope="col">
                Estado
              </TableCell>
              <TableCell component="th" scope="col">
                Acciones
              </TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {visibleItems.map((item) => (
              <TableRow key={String(item.id)}>
                <TableCell component="th" scope="row">
                  {item.name}
                </TableCell>
                <TableCell>{catalogTypeLabel(item.catalogType)}</TableCell>
                <TableCell>{item.isShared ? "Sí" : "No"}</TableCell>
                <TableCell>{item.isActive ? "Activo" : "Inactivo"}</TableCell>
                <TableCell>
                  {renamingId === String(item.id) ? (
                    <form
                      onSubmit={(event) => void submitRename(event, item)}
                      noValidate
                      aria-label={`Renombrar ${item.name}`}
                    >
                      <TextField
                        label={`Nuevo nombre para ${item.name}`}
                        value={renameName}
                        onChange={setRenameName}
                        required
                        maxLength={200}
                        error={renameError ?? undefined}
                        disabled={mutation.pending}
                      />
                      <Button
                        className="button"
                        type="submit"
                        aria-label={`Guardar nombre de ${item.name}`}
                        disabled={mutation.pending}
                        aria-busy={mutation.pending}
                      >
                        Guardar
                      </Button>{" "}
                      <Button
                        className="button button-secondary"
                        type="button"
                        aria-label={`Cancelar renombrado de ${item.name}`}
                        disabled={mutation.pending}
                        onClick={cancelRename}
                      >
                        Cancelar
                      </Button>
                    </form>
                  ) : (
                    <RowButton
                      onClick={() => startRename(item)}
                      disabled={mutation.pending}
                      label={`Renombrar ${item.name}`}
                    >
                      Renombrar
                    </RowButton>
                  )}{" "}
                  {item.isActive ? (
                    <RowButton
                      onClick={() => void toggle(item)}
                      disabled={mutation.pending}
                      label={`Desactivar ${item.name}`}
                    >
                      Desactivar
                    </RowButton>
                  ) : (
                    <RowButton
                      onClick={() => void toggle(item)}
                      disabled={mutation.pending}
                      label={`Activar ${item.name}`}
                    >
                      Activar
                    </RowButton>
                  )}
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>
      {visibleItems.length === 0 ? (
        <p role="status">
          {items.length === 0
            ? "El catálogo compartido no tiene registros."
            : "No hay registros que coincidan con el filtro."}
        </p>
      ) : null}

      <Box component="fieldset" sx={{ border: 0, p: 0, m: 0, mb: 2 }}>
        <Legend>Alta de registro</Legend>
        <Hint>
          El servidor valida el tipo, el nombre y si el tipo admite compartición; esta pantalla no
          duplica esas reglas. Los tipos del alta los entrega el servidor.
        </Hint>
        {typesError ? <Banner tone="error">{typesError}</Banner> : null}
        <form onSubmit={(event) => void submitCreate(event)} noValidate>
          <SelectField
            label="Tipo de catálogo del registro nuevo"
            hint={
              typesLoading
                ? "Cargando los tipos de catálogo del servidor…"
                : typesError
                  ? "El alta está deshabilitada porque no se pudo cargar la lista de tipos del servidor."
                  : types.length === 0
                    ? "El servidor no ofreció tipos de catálogo; el alta está deshabilitada."
                    : "Los tipos los entrega el servidor; el navegador no los inventa."
            }
            value={newType}
            onChange={setNewType}
            options={[
              { value: "", label: "Seleccione un tipo de catálogo" },
              ...types.map((type) => ({ value: type, label: catalogTypeLabel(type) })),
            ]}
            required
            disabled={mutation.pending || !canCreate}
          />
          <TextField
            label="Nombre del registro nuevo"
            value={newName}
            onChange={setNewName}
            required
            maxLength={200}
            disabled={mutation.pending}
          />
          <CheckboxField
            label="Compartido entre tenants"
            checked={isShared}
            onChange={setIsShared}
            hint="El servidor decide si el tipo de catálogo admite compartición."
            disabled={mutation.pending}
          />
          {createError ? <FieldError role="alert">{createError}</FieldError> : null}
          <Button
            className="button"
            type="submit"
            disabled={mutation.pending || !canCreate}
            aria-busy={mutation.pending}
          >
            Crear registro
          </Button>
        </form>
      </Box>
    </PanelCard>
  );
}
