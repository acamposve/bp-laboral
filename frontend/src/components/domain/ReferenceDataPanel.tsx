import { useId, useState } from "react";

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
import { SelectField, TextField } from "../forms/Fields";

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
    <button
      className="button button-secondary"
      type="button"
      aria-label={label}
      disabled={disabled}
      onClick={onClick}
    >
      {children}
    </button>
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
  const headingId = useId();
  const sharedId = useId();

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
    <section className="panel" aria-labelledby={headingId} style={{ marginTop: "1rem" }}>
      <h2 className="panel-title" id={headingId}>
        Catálogo compartido de referencia
      </h2>
      <p className="field-hint">
        Los registros pertenecen al tenant de referencia de la plataforma y los entrega el servidor.
        Cada acción se autoriza y valida en el servidor; después de cada cambio la lista se vuelve a
        leer del servidor.
      </p>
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

      <table className="data-table" aria-busy={mutation.pending}>
        <caption>
          Registros del catálogo compartido: nombre, tipo, compartición entre tenants y estado.
        </caption>
        <thead>
          <tr>
            <th scope="col">Nombre</th>
            <th scope="col">Tipo</th>
            <th scope="col">Compartido</th>
            <th scope="col">Estado</th>
            <th scope="col">Acciones</th>
          </tr>
        </thead>
        <tbody>
          {visibleItems.map((item) => (
            <tr key={String(item.id)}>
              <th scope="row">{item.name}</th>
              <td>{catalogTypeLabel(item.catalogType)}</td>
              <td>{item.isShared ? "Sí" : "No"}</td>
              <td>{item.isActive ? "Activo" : "Inactivo"}</td>
              <td>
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
                    <button
                      className="button"
                      type="submit"
                      aria-label={`Guardar nombre de ${item.name}`}
                      disabled={mutation.pending}
                      aria-busy={mutation.pending}
                    >
                      Guardar
                    </button>{" "}
                    <button
                      className="button button-secondary"
                      type="button"
                      aria-label={`Cancelar renombrado de ${item.name}`}
                      disabled={mutation.pending}
                      onClick={cancelRename}
                    >
                      Cancelar
                    </button>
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
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      {visibleItems.length === 0 ? (
        <p role="status">
          {items.length === 0
            ? "El catálogo compartido no tiene registros."
            : "No hay registros que coincidan con el filtro."}
        </p>
      ) : null}

      <fieldset className="field" style={{ border: 0, padding: 0, margin: 0 }}>
        <legend className="field-label">Alta de registro</legend>
        <p className="field-hint">
          El servidor valida el tipo, el nombre y si el tipo admite compartición; esta pantalla no
          duplica esas reglas. Los tipos del alta los entrega el servidor.
        </p>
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
          <div className="field">
            <label className="field-label" htmlFor={sharedId}>
              <input
                id={sharedId}
                type="checkbox"
                checked={isShared}
                disabled={mutation.pending}
                aria-describedby={`${sharedId}-hint`}
                onChange={(event) => setIsShared(event.target.checked)}
              />{" "}
              Compartido entre tenants
            </label>
            <p className="field-hint" id={`${sharedId}-hint`}>
              El servidor decide si el tipo de catálogo admite compartición.
            </p>
          </div>
          {createError ? (
            <p className="field-error" role="alert">
              {createError}
            </p>
          ) : null}
          <button
            className="button"
            type="submit"
            disabled={mutation.pending || !canCreate}
            aria-busy={mutation.pending}
          >
            Crear registro
          </button>
        </form>
      </fieldset>
    </section>
  );
}
