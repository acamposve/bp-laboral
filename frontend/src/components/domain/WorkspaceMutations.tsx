import { useId, useState } from "react";

import {
  createGlossaryEntry,
  createInterestLink,
  createUser,
  deactivateGlossaryEntry,
  deactivateInterestLink,
  deactivateUser,
  replaceCompanyScale,
  updateCompanyName,
  updateGlossaryEntry,
  updateInterestLink,
  updateUser,
} from "../../api/commands";
import type { UpdateUserInput } from "../../api/commands";
import type {
  CompanyProfile,
  GlossaryEntryRow,
  InterestLinkRow,
  UserRow,
} from "../../api/workspace";
import { useMutation } from "../../hooks/useMutation";
import { Banner } from "../Status";
import {
  NumberField,
  SelectField,
  TextField,
  parseDecimalInput,
  parseIntInput,
} from "../forms/Fields";
import { WritePanel } from "./Mutations";

import type { ReactNode } from "react";

/**
 * F6 write surfaces for the screens that still needed the legacy Razor forms: the company name, its
 * salary scale, the tenant users and the interest-link / glossary catalogs.
 *
 * No business rule is evaluated here. The scale command is a wholesale replacement and the server
 * validates it (starts at 0, contiguous, non-overlapping, positive salary), so the form checks only
 * presence and numeric format: a gap or an overlap is always reported by the server in its
 * sanitized `ProblemDetails` and shown through the shared banner. Money travels as the decimal
 * string of `parseDecimalInput`; points travel as integers. A rejected scale never replaces the
 * stored one because the server rejects the whole replacement.
 */

const SCALE_CATEGORY_OPTIONS = [
  { value: "1", label: "Administrativo" },
  { value: "2", label: "Taller" },
];

/** `ScaleCategory` on the wire is numeric; `ApiCompanyProfileView.scales` reports the name. */
const SCALE_CATEGORY_NAMES: Record<string, string> = {
  "1": "Administrative",
  "2": "Plant",
};

/**
 * Closed role set of the tenant surface. `PlatformAdmin` (3) is deliberately absent: it is a
 * platform role and this screen must never offer it as an option. The numeric value is shown
 * because it is the value that travels in the contract (`UserRole`) and it keeps the option text
 * distinct from the role label of the read-only listing above.
 */
const USER_ROLE_OPTIONS = [
  { value: "1", label: "Prueba (1)" },
  { value: "2", label: "Cliente (2)" },
  { value: "4", label: "Administrador del tenant (4)" },
];

/** `ApiUserView` reports the role name; the form works with the numeric wire value. */
const USER_ROLE_VALUES: Record<string, string> = {
  Customer: "2",
  PlatformAdmin: "3",
  TenantAdmin: "4",
  Trial: "1",
};

const USER_STATUS_OPTIONS = [
  { value: "1", label: "Activo (1)" },
  { value: "2", label: "Inactivo (2)" },
];

const USER_STATUS_VALUES: Record<string, string> = {
  Active: "1",
  Inactive: "2",
};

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
  children,
}: {
  pending: boolean;
  secondary?: boolean;
  children: ReactNode;
}) {
  return (
    <button
      className={secondary ? "button button-secondary" : "button"}
      type="submit"
      disabled={pending}
      aria-busy={pending}
    >
      {pending ? "Guardando…" : children}
    </button>
  );
}

/**
 * Password input kept local to this module: `Fields.tsx` has no password control and this one must
 * never prefill, echo or persist a value beyond the form field. It mirrors the accessibility
 * contract of `TextField` (explicit `<label for>`, hint through `aria-describedby`).
 */
function PasswordField({
  label,
  hint,
  value,
  onChange,
  disabled,
}: {
  label: string;
  hint: string;
  value: string;
  onChange: (value: string) => void;
  disabled?: boolean;
}) {
  const id = useId();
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
        className="text-input"
        type="password"
        autoComplete="new-password"
        value={value}
        disabled={disabled}
        aria-describedby={`${id}-hint`}
        onChange={(event) => onChange(event.target.value)}
      />
    </div>
  );
}

// ---------------------------------------------------------------- company

export function CompanyNamePanel({
  profile,
  onChanged,
}: {
  profile: CompanyProfile;
  onChanged: () => void;
}) {
  const mutation = useMutation();
  const [name, setName] = useState(profile.name);
  const [nameError, setNameError] = useState<string | null>(null);

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const trimmed = name.trim();
    if (trimmed.length === 0) {
      setNameError("El nombre de la empresa es obligatorio.");
      return;
    }
    setNameError(null);
    const saved = await mutation.run(
      () => updateCompanyName({ name: trimmed }),
      "Nombre de la empresa actualizado.",
    );
    if (saved) onChanged();
  }

  return (
    <WritePanel
      title="Nombre de la empresa"
      description="Renombra la empresa del tenant activo. El servidor valida el nombre y devuelve el perfil actualizado; la pantalla no deduce nada."
      permission="Companies.Update"
    >
      <Feedback error={mutation.error} success={mutation.success} />
      <form onSubmit={(event) => void submit(event)} noValidate>
        <TextField
          label="Nombre de la empresa"
          value={name}
          onChange={setName}
          required
          maxLength={200}
          error={nameError ?? undefined}
          disabled={mutation.pending}
        />
        <SubmitButton pending={mutation.pending}>Guardar nombre</SubmitButton>
      </form>
    </WritePanel>
  );
}

type BandDraft = {
  fromPoints: string;
  toPoints: string;
  monthlySalary: string;
};

const EMPTY_BAND: BandDraft = { fromPoints: "", toPoints: "", monthlySalary: "" };

export function CompanyScalePanel({
  profile,
  onChanged,
}: {
  profile: CompanyProfile;
  onChanged: () => void;
}) {
  const mutation = useMutation();
  const [category, setCategory] = useState("1");
  const [bands, setBands] = useState<BandDraft[]>([{ ...EMPTY_BAND }]);
  const [fieldError, setFieldError] = useState<string | null>(null);

  const storedScale = profile.scales.find(
    (scale) => scale.category === SCALE_CATEGORY_NAMES[category],
  );

  function updateBand(index: number, key: keyof BandDraft, value: string) {
    setBands((current) =>
      current.map((band, position) => (position === index ? { ...band, [key]: value } : band)),
    );
  }

  /** Presence and numeric format only: the scale rules belong to the server. */
  function buildBands(): { fromPoints: number; toPoints: number; monthlySalary: string }[] | null {
    const payload: { fromPoints: number; toPoints: number; monthlySalary: string }[] = [];
    for (let index = 0; index < bands.length; index += 1) {
      const band = bands[index];
      const fromPoints = parseIntInput(band.fromPoints);
      const toPoints = parseIntInput(band.toPoints);
      const monthlySalary = parseDecimalInput(band.monthlySalary);
      if (fromPoints === null || toPoints === null) {
        setFieldError(`La banda ${index + 1} necesita puntos enteros en «Desde» y «Hasta».`);
        return null;
      }
      if (monthlySalary === null) {
        setFieldError(`La banda ${index + 1} necesita un salario mensual numérico.`);
        return null;
      }
      payload.push({ fromPoints, toPoints, monthlySalary });
    }
    return payload;
  }

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const payload = buildBands();
    if (payload === null) return;
    setFieldError(null);
    const saved = await mutation.run(
      () => replaceCompanyScale(category === "2" ? 2 : 1, { bands: payload }),
      "Escala salarial actualizada.",
    );
    if (saved) onChanged();
  }

  return (
    <WritePanel
      title="Escala salarial por categoría"
      description="La escala se reemplaza completa por categoría y la valida el servidor: debe empezar en 0, ser contigua, sin solapamientos y con salario positivo. Una escala rechazada nunca reemplaza la guardada; esta pantalla solo comprueba que los valores estén presentes y sean numéricos."
      permission="Companies.Update"
    >
      <Feedback error={mutation.error} success={mutation.success} />
      <p className="field-hint">
        {storedScale
          ? `Escala vigente: ${String(storedScale.bandCount)} tramo(s) de ${String(storedScale.fromPoints)} a ${String(storedScale.toPoints)} puntos.`
          : "La categoría elegida todavía no tiene una escala guardada."}
      </p>
      <form onSubmit={(event) => void submit(event)} noValidate>
        <SelectField
          label="Categoría"
          value={category}
          onChange={setCategory}
          options={SCALE_CATEGORY_OPTIONS}
          required
          disabled={mutation.pending}
        />
        {bands.map((band, index) => (
          <fieldset className="field" style={{ border: 0, padding: 0, margin: 0 }} key={index}>
            <legend className="field-label">Banda {index + 1}</legend>
            <NumberField
              label="Desde (puntos)"
              value={band.fromPoints}
              onChange={(value) => updateBand(index, "fromPoints", value)}
              min={0}
              step="1"
              required
              disabled={mutation.pending}
            />
            <NumberField
              label="Hasta (puntos)"
              value={band.toPoints}
              onChange={(value) => updateBand(index, "toPoints", value)}
              min={0}
              step="1"
              required
              disabled={mutation.pending}
            />
            <NumberField
              label="Salario mensual"
              hint="Importe decimal; se envía tal cual, sin convertirlo a número en el navegador."
              value={band.monthlySalary}
              onChange={(value) => updateBand(index, "monthlySalary", value)}
              min={0}
              required
              disabled={mutation.pending}
            />
            <button
              className="button button-secondary"
              type="button"
              aria-label={`Quitar banda ${index + 1}`}
              disabled={mutation.pending || bands.length === 1}
              onClick={() =>
                setBands((current) => current.filter((_, position) => position !== index))
              }
            >
              Quitar
            </button>
          </fieldset>
        ))}
        <button
          className="button button-secondary"
          type="button"
          disabled={mutation.pending}
          onClick={() => setBands((current) => [...current, { ...EMPTY_BAND }])}
        >
          Agregar banda
        </button>
        {fieldError ? (
          <p className="field-error" role="alert">
            {fieldError}
          </p>
        ) : null}
        <SubmitButton pending={mutation.pending}>Guardar escala salarial</SubmitButton>
      </form>
    </WritePanel>
  );
}

// ---------------------------------------------------------------- users

export function UserAdminPanel({ users, onChanged }: { users: UserRow[]; onChanged: () => void }) {
  const createMutation = useMutation();
  const editMutation = useMutation();
  const deactivateMutation = useMutation();

  const [newEmail, setNewEmail] = useState("");
  const [newRole, setNewRole] = useState("2");
  const [newPassword, setNewPassword] = useState("");
  const [createError, setCreateError] = useState<string | null>(null);

  const [editId, setEditId] = useState("");
  const [editEmail, setEditEmail] = useState("");
  const [editRole, setEditRole] = useState("");
  const [editStatus, setEditStatus] = useState("1");
  const [editPassword, setEditPassword] = useState("");
  const [editError, setEditError] = useState<string | null>(null);

  const [deactivateId, setDeactivateId] = useState("");

  const activeUsers = users.filter((user) => user.status === "Active");
  const editingUser = users.find((user) => String(user.id) === editId);
  const editedRoleValue = editingUser ? (USER_ROLE_VALUES[editingUser.role] ?? "") : "";
  const editedRoleOffered = USER_ROLE_OPTIONS.some((option) => option.value === editedRoleValue);

  /** Populating the form happens in the change handler, never in an effect. */
  function loadForEdit(userId: string) {
    setEditId(userId);
    const user = users.find((candidate) => String(candidate.id) === userId);
    if (!user) {
      setEditEmail("");
      setEditRole("");
      setEditStatus("1");
      setEditPassword("");
      return;
    }
    setEditEmail(user.email);
    const roleValue = USER_ROLE_VALUES[user.role] ?? "";
    setEditRole(USER_ROLE_OPTIONS.some((option) => option.value === roleValue) ? roleValue : "");
    setEditStatus(USER_STATUS_VALUES[user.status] ?? "1");
    setEditPassword("");
  }

  async function submitCreate(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const email = newEmail.trim();
    const role = parseIntInput(newRole);
    if (email.length === 0) {
      setCreateError("Indique el correo electrónico del usuario nuevo.");
      return;
    }
    if (role === null) {
      setCreateError("Seleccione un rol para el usuario nuevo.");
      return;
    }
    if (newPassword.length === 0) {
      setCreateError("Indique una contraseña inicial para el usuario nuevo.");
      return;
    }
    setCreateError(null);
    const created = await createMutation.run(
      () => createUser({ email, role, password: newPassword }),
      "Usuario creado.",
    );
    if (created) {
      setNewEmail("");
      setNewPassword("");
      onChanged();
    }
  }

  async function submitEdit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const userId = parseIntInput(editId);
    const email = editEmail.trim();
    const status = parseIntInput(editStatus);
    if (userId === null) {
      setEditError("Seleccione un usuario para editar.");
      return;
    }
    if (email.length === 0) {
      setEditError("Indique el correo electrónico del usuario.");
      return;
    }
    if (status === null) {
      setEditError("Seleccione un estado para el usuario.");
      return;
    }
    const role = editRole === "" ? null : parseIntInput(editRole);
    if (editRole !== "" && role === null) {
      setEditError("Seleccione un rol válido.");
      return;
    }

    const input: UpdateUserInput = { email, status };
    if (role !== null) input.role = role;
    // An empty field means "no change": the password is never resent nor prefilled.
    if (editPassword !== "") input.newPassword = editPassword;

    setEditError(null);
    const saved = await editMutation.run(() => updateUser(userId, input), "Usuario actualizado.");
    if (saved) {
      setEditPassword("");
      onChanged();
    }
  }

  async function submitDeactivate(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const userId = parseIntInput(deactivateId);
    if (userId === null) return;
    const saved = await deactivateMutation.run(
      () => deactivateUser(userId),
      "Usuario desactivado.",
    );
    if (saved) {
      setDeactivateId("");
      onChanged();
    }
  }

  return (
    <WritePanel
      title="Usuarios del tenant"
      description="Alta, edición y desactivación de usuarios del tenant activo. Crear requiere el permiso Users.Create, editar requiere Users.Update y desactivar requiere Users.Delete; el servidor vuelve a autorizar cada acción y valida el correo y el rol. Las contraseñas nunca se muestran ni se rellenan."
      permission="Users.Create"
    >
      <fieldset className="field" style={{ border: 0, padding: 0, margin: 0 }}>
        <legend className="field-label">Crear usuario</legend>
        <p className="field-hint">Requiere el permiso Users.Create.</p>
        <Feedback error={createMutation.error} success={createMutation.success} />
        <form onSubmit={(event) => void submitCreate(event)} noValidate>
          <TextField
            label="Correo electrónico del usuario nuevo"
            value={newEmail}
            onChange={setNewEmail}
            required
            maxLength={200}
            disabled={createMutation.pending}
          />
          <SelectField
            label="Rol del usuario nuevo"
            value={newRole}
            onChange={setNewRole}
            options={USER_ROLE_OPTIONS}
            required
            disabled={createMutation.pending}
          />
          <PasswordField
            label="Contraseña inicial"
            hint="Se envía al servidor y no se vuelve a mostrar."
            value={newPassword}
            onChange={setNewPassword}
            disabled={createMutation.pending}
          />
          {createError ? (
            <p className="field-error" role="alert">
              {createError}
            </p>
          ) : null}
          <SubmitButton pending={createMutation.pending}>Crear usuario</SubmitButton>
        </form>
      </fieldset>

      <fieldset className="field" style={{ border: 0, padding: 0, margin: 0 }}>
        <legend className="field-label">Editar usuario</legend>
        <p className="field-hint">Requiere el permiso Users.Update.</p>
        <Feedback error={editMutation.error} success={editMutation.success} />
        <SelectField
          label="Usuario a editar"
          value={editId}
          onChange={loadForEdit}
          options={[
            { value: "", label: "Seleccione un usuario" },
            ...users.map((user) => ({ value: String(user.id), label: user.email })),
          ]}
          disabled={editMutation.pending || users.length === 0}
        />
        <form onSubmit={(event) => void submitEdit(event)} noValidate>
          <TextField
            label="Correo electrónico"
            value={editEmail}
            onChange={setEditEmail}
            required
            maxLength={200}
            disabled={editMutation.pending || editId === ""}
          />
          <SelectField
            label="Rol"
            hint={
              editedRoleOffered
                ? undefined
                : "El rol de plataforma de este usuario no se gestiona aquí; se conserva sin cambios."
            }
            value={editRole}
            onChange={setEditRole}
            options={USER_ROLE_OPTIONS}
            disabled={editMutation.pending || editId === "" || !editedRoleOffered}
          />
          <SelectField
            label="Estado"
            value={editStatus}
            onChange={setEditStatus}
            options={USER_STATUS_OPTIONS}
            required
            disabled={editMutation.pending || editId === ""}
          />
          <PasswordField
            label="Nueva contraseña (opcional)"
            hint="Déjela vacía para conservar la contraseña actual; una contraseña escrita aquí no se vuelve a mostrar."
            value={editPassword}
            onChange={setEditPassword}
            disabled={editMutation.pending || editId === ""}
          />
          {editError ? (
            <p className="field-error" role="alert">
              {editError}
            </p>
          ) : null}
          <SubmitButton pending={editMutation.pending}>Guardar cambios</SubmitButton>
        </form>
      </fieldset>

      <fieldset className="field" style={{ border: 0, padding: 0, margin: 0 }}>
        <legend className="field-label">Desactivar usuario</legend>
        <p className="field-hint">
          Requiere el permiso Users.Delete. La desactivación retira el acceso y conserva el
          registro.
        </p>
        <Feedback error={deactivateMutation.error} success={deactivateMutation.success} />
        <form onSubmit={(event) => void submitDeactivate(event)}>
          <SelectField
            label="Usuario a desactivar"
            value={deactivateId}
            onChange={setDeactivateId}
            options={[
              { value: "", label: "Seleccione un usuario activo" },
              ...activeUsers.map((user) => ({ value: String(user.id), label: user.email })),
            ]}
            disabled={deactivateMutation.pending || activeUsers.length === 0}
          />
          <SubmitButton pending={deactivateMutation.pending} secondary>
            Desactivar usuario
          </SubmitButton>
        </form>
      </fieldset>
    </WritePanel>
  );
}

// ---------------------------------------------------------------- catalogs

export function LinkPanel({
  links,
  onChanged,
}: {
  links: InterestLinkRow[];
  onChanged: () => void;
}) {
  const createMutation = useMutation();
  const editMutation = useMutation();
  const deactivateMutation = useMutation();

  const [title, setTitle] = useState("");
  const [url, setUrl] = useState("");
  const [createError, setCreateError] = useState<string | null>(null);

  const [editId, setEditId] = useState("");
  const [editTitle, setEditTitle] = useState("");
  const [editUrl, setEditUrl] = useState("");
  const [editError, setEditError] = useState<string | null>(null);

  const [deactivateId, setDeactivateId] = useState("");

  const activeLinks = links.filter((link) => link.isActive);

  function loadForEdit(linkId: string) {
    setEditId(linkId);
    const link = links.find((candidate) => String(candidate.id) === linkId);
    setEditTitle(link?.title ?? "");
    setEditUrl(link?.url ?? "");
  }

  async function submitCreate(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const payload = { title: title.trim(), url: url.trim() };
    if (payload.title.length === 0) {
      setCreateError("Indique el título del enlace.");
      return;
    }
    if (payload.url.length === 0) {
      setCreateError("Indique la dirección del enlace.");
      return;
    }
    setCreateError(null);
    const created = await createMutation.run(() => createInterestLink(payload), "Enlace creado.");
    if (created) {
      setTitle("");
      setUrl("");
      onChanged();
    }
  }

  async function submitEdit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const linkId = parseIntInput(editId);
    if (linkId === null) {
      setEditError("Seleccione un enlace para editar.");
      return;
    }
    const payload = { title: editTitle.trim(), url: editUrl.trim() };
    if (payload.title.length === 0) {
      setEditError("Indique el título del enlace.");
      return;
    }
    if (payload.url.length === 0) {
      setEditError("Indique la dirección del enlace.");
      return;
    }
    setEditError(null);
    const saved = await editMutation.run(
      () => updateInterestLink(linkId, payload),
      "Enlace actualizado.",
    );
    if (saved) onChanged();
  }

  async function submitDeactivate(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const linkId = parseIntInput(deactivateId);
    if (linkId === null) return;
    // The command answers 204 with no body, so success is the absence of an error.
    const saved = await deactivateMutation.run(async () => {
      await deactivateInterestLink(linkId);
      return true;
    }, "Enlace desactivado.");
    if (saved) {
      setDeactivateId("");
      onChanged();
    }
  }

  return (
    <WritePanel
      title="Enlaces de interés"
      description="Alta, edición y desactivación de los enlaces de interés del tenant. La dirección la valida el servidor y esta pantalla no la transforma."
      permission="Links.Update"
    >
      <fieldset className="field" style={{ border: 0, padding: 0, margin: 0 }}>
        <legend className="field-label">Crear enlace</legend>
        <Feedback error={createMutation.error} success={createMutation.success} />
        <form onSubmit={(event) => void submitCreate(event)} noValidate>
          <TextField
            label="Título del enlace"
            value={title}
            onChange={setTitle}
            required
            maxLength={200}
            disabled={createMutation.pending}
          />
          <TextField
            label="URL del enlace"
            value={url}
            onChange={setUrl}
            required
            maxLength={500}
            disabled={createMutation.pending}
          />
          {createError ? (
            <p className="field-error" role="alert">
              {createError}
            </p>
          ) : null}
          <SubmitButton pending={createMutation.pending}>Crear enlace</SubmitButton>
        </form>
      </fieldset>

      <fieldset className="field" style={{ border: 0, padding: 0, margin: 0 }}>
        <legend className="field-label">Editar enlace</legend>
        <Feedback error={editMutation.error} success={editMutation.success} />
        <SelectField
          label="Enlace a editar"
          value={editId}
          onChange={loadForEdit}
          options={[
            { value: "", label: "Seleccione un enlace" },
            ...links.map((link) => ({ value: String(link.id), label: link.title })),
          ]}
          disabled={editMutation.pending || links.length === 0}
        />
        <form onSubmit={(event) => void submitEdit(event)} noValidate>
          <TextField
            label="Título del enlace"
            value={editTitle}
            onChange={setEditTitle}
            required
            maxLength={200}
            disabled={editMutation.pending || editId === ""}
          />
          <TextField
            label="URL del enlace"
            value={editUrl}
            onChange={setEditUrl}
            required
            maxLength={500}
            disabled={editMutation.pending || editId === ""}
          />
          {editError ? (
            <p className="field-error" role="alert">
              {editError}
            </p>
          ) : null}
          <SubmitButton pending={editMutation.pending}>Guardar enlace</SubmitButton>
        </form>
      </fieldset>

      <fieldset className="field" style={{ border: 0, padding: 0, margin: 0 }}>
        <legend className="field-label">Desactivar enlace</legend>
        <Feedback error={deactivateMutation.error} success={deactivateMutation.success} />
        <form onSubmit={(event) => void submitDeactivate(event)}>
          <SelectField
            label="Enlace a desactivar"
            value={deactivateId}
            onChange={setDeactivateId}
            options={[
              { value: "", label: "Seleccione un enlace activo" },
              ...activeLinks.map((link) => ({ value: String(link.id), label: link.title })),
            ]}
            disabled={deactivateMutation.pending || activeLinks.length === 0}
          />
          <SubmitButton pending={deactivateMutation.pending} secondary>
            Desactivar enlace
          </SubmitButton>
        </form>
      </fieldset>
    </WritePanel>
  );
}

export function GlossaryPanel({
  glossary,
  onChanged,
}: {
  glossary: GlossaryEntryRow[];
  onChanged: () => void;
}) {
  const createMutation = useMutation();
  const editMutation = useMutation();
  const deactivateMutation = useMutation();

  const [term, setTerm] = useState("");
  const [definition, setDefinition] = useState("");
  const [createError, setCreateError] = useState<string | null>(null);

  const [editId, setEditId] = useState("");
  const [editTerm, setEditTerm] = useState("");
  const [editDefinition, setEditDefinition] = useState("");
  const [editError, setEditError] = useState<string | null>(null);

  const [deactivateId, setDeactivateId] = useState("");

  const activeEntries = glossary.filter((entry) => entry.isActive);

  function loadForEdit(entryId: string) {
    setEditId(entryId);
    const entry = glossary.find((candidate) => String(candidate.id) === entryId);
    setEditTerm(entry?.term ?? "");
    setEditDefinition(entry?.definition ?? "");
  }

  async function submitCreate(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const payload = { term: term.trim(), definition: definition.trim() };
    if (payload.term.length === 0) {
      setCreateError("Indique el término del glosario.");
      return;
    }
    if (payload.definition.length === 0) {
      setCreateError("Indique la definición del término.");
      return;
    }
    setCreateError(null);
    const created = await createMutation.run(
      () => createGlossaryEntry(payload),
      "Término agregado al glosario.",
    );
    if (created) {
      setTerm("");
      setDefinition("");
      onChanged();
    }
  }

  async function submitEdit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const entryId = parseIntInput(editId);
    if (entryId === null) {
      setEditError("Seleccione un término para editar.");
      return;
    }
    const payload = { term: editTerm.trim(), definition: editDefinition.trim() };
    if (payload.term.length === 0) {
      setEditError("Indique el término del glosario.");
      return;
    }
    if (payload.definition.length === 0) {
      setEditError("Indique la definición del término.");
      return;
    }
    setEditError(null);
    const saved = await editMutation.run(
      () => updateGlossaryEntry(entryId, payload),
      "Término actualizado.",
    );
    if (saved) onChanged();
  }

  async function submitDeactivate(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const entryId = parseIntInput(deactivateId);
    if (entryId === null) return;
    // The command answers 204 with no body, so success is the absence of an error.
    const saved = await deactivateMutation.run(async () => {
      await deactivateGlossaryEntry(entryId);
      return true;
    }, "Término desactivado.");
    if (saved) {
      setDeactivateId("");
      onChanged();
    }
  }

  return (
    <WritePanel
      title="Glosario del tenant"
      description="Alta, edición y desactivación de términos del glosario. El término duplicado lo rechaza el servidor; esta pantalla no compara términos."
      permission="Glossary.Update"
    >
      <fieldset className="field" style={{ border: 0, padding: 0, margin: 0 }}>
        <legend className="field-label">Agregar término</legend>
        <Feedback error={createMutation.error} success={createMutation.success} />
        <form onSubmit={(event) => void submitCreate(event)} noValidate>
          <TextField
            label="Término"
            value={term}
            onChange={setTerm}
            required
            maxLength={200}
            disabled={createMutation.pending}
          />
          <TextField
            label="Definición"
            value={definition}
            onChange={setDefinition}
            required
            maxLength={2000}
            disabled={createMutation.pending}
          />
          {createError ? (
            <p className="field-error" role="alert">
              {createError}
            </p>
          ) : null}
          <SubmitButton pending={createMutation.pending}>Agregar término</SubmitButton>
        </form>
      </fieldset>

      <fieldset className="field" style={{ border: 0, padding: 0, margin: 0 }}>
        <legend className="field-label">Editar término</legend>
        <Feedback error={editMutation.error} success={editMutation.success} />
        <SelectField
          label="Término a editar"
          value={editId}
          onChange={loadForEdit}
          options={[
            { value: "", label: "Seleccione un término" },
            ...glossary.map((entry) => ({ value: String(entry.id), label: entry.term })),
          ]}
          disabled={editMutation.pending || glossary.length === 0}
        />
        <form onSubmit={(event) => void submitEdit(event)} noValidate>
          <TextField
            label="Término"
            value={editTerm}
            onChange={setEditTerm}
            required
            maxLength={200}
            disabled={editMutation.pending || editId === ""}
          />
          <TextField
            label="Definición"
            value={editDefinition}
            onChange={setEditDefinition}
            required
            maxLength={2000}
            disabled={editMutation.pending || editId === ""}
          />
          {editError ? (
            <p className="field-error" role="alert">
              {editError}
            </p>
          ) : null}
          <SubmitButton pending={editMutation.pending}>Guardar término</SubmitButton>
        </form>
      </fieldset>

      <fieldset className="field" style={{ border: 0, padding: 0, margin: 0 }}>
        <legend className="field-label">Desactivar término</legend>
        <Feedback error={deactivateMutation.error} success={deactivateMutation.success} />
        <form onSubmit={(event) => void submitDeactivate(event)}>
          <SelectField
            label="Término a desactivar"
            value={deactivateId}
            onChange={setDeactivateId}
            options={[
              { value: "", label: "Seleccione un término activo" },
              ...activeEntries.map((entry) => ({ value: String(entry.id), label: entry.term })),
            ]}
            disabled={deactivateMutation.pending || activeEntries.length === 0}
          />
          <SubmitButton pending={deactivateMutation.pending} secondary>
            Desactivar término
          </SubmitButton>
        </form>
      </fieldset>
    </WritePanel>
  );
}

/**
 * Los dos grupos del catálogo comparten pantalla pero no permiso: `WritePanel` autoriza uno solo, así
 * que cada grupo conserva su propio panel y una sesión puede tener enlaces y no glosario.
 */
export function CatalogWritePanel({
  links,
  glossary,
  onChanged,
}: {
  links: InterestLinkRow[];
  glossary: GlossaryEntryRow[];
  onChanged: () => void;
}) {
  return (
    <>
      <LinkPanel links={links} onChanged={onChanged} />
      <GlossaryPanel glossary={glossary} onChanged={onChanged} />
    </>
  );
}
