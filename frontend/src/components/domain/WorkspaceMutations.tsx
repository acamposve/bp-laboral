import Box from "@mui/material/Box";
import { FieldError, Hint, Legend } from "../ui/Text";
import { Button } from "../ui/Button";
import { useState } from "react";

import {
  createUser,
  deactivateUser,
  replaceCompanyScale,
  updateCompanyName,
  updateUser,
} from "../../api/commands";
import type { UpdateUserInput } from "../../api/commands";
import type {
  CompanyProfile,
  UserRow,
} from "../../api/workspace";
import { useMutation } from "../../hooks/useMutation";
import { FormGrid, FormItem } from "../ui/FormGrid";
import { FormDrawer } from "../ui/FormDrawer";
import { MutationFeedback } from "../ui/MutationFeedback";
import {
  NumberField,
  PasswordField,
  SelectField,
  TextField,
  parseDecimalInput,
  parseIntInput,
} from "../forms/Fields";
import { WritePanel } from "./Mutations";
import { canWrite } from "../../session/access";
import { useSession } from "../../session/SessionContext";

/**
 * F6 write surfaces for the company name, salary scale and tenant users.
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
  return <MutationFeedback error={error} success={success} />;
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
  const [open, setOpen] = useState(false);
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
    <>
      <WritePanel
        title="Nombre de la empresa"
        description="Renombra la empresa del tenant activo. El servidor valida el nombre y devuelve el perfil actualizado; la pantalla no deduce nada."
        permission="Companies.Update"
      >
        <Button className="button" type="button" onClick={() => setOpen(true)}>
          Editar nombre
        </Button>
      </WritePanel>
      <FormDrawer
        open={open}
        title="Nombre de la empresa"
        onClose={() => setOpen(false)}
        onSubmit={(event) => void submit(event)}
        pending={mutation.pending}
        saveLabel="Guardar nombre"
        error={mutation.error}
        success={mutation.success}
      >
        <TextField
          label="Nombre de la empresa"
          value={name}
          onChange={setName}
          required
          maxLength={200}
          error={nameError ?? undefined}
          disabled={mutation.pending}
        />
      </FormDrawer>
    </>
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
  const [open, setOpen] = useState(false);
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
    <>
      <WritePanel
        title="Escala salarial por categoría"
        description="La escala se reemplaza completa por categoría y la valida el servidor: debe empezar en 0, ser contigua, sin solapamientos y con salario positivo. Una escala rechazada nunca reemplaza la guardada; esta pantalla solo comprueba que los valores estén presentes y sean numéricos."
        permission="Companies.Update"
      >
        <Button className="button" type="button" onClick={() => setOpen(true)}>
          Editar escala salarial
        </Button>
      </WritePanel>
      <FormDrawer
        open={open}
        title="Escala salarial por categoría"
        onClose={() => setOpen(false)}
        onSubmit={(event) => void submit(event)}
        pending={mutation.pending}
        saveLabel="Guardar escala salarial"
        error={mutation.error}
        success={mutation.success}
      >
        <Hint>
          {storedScale
            ? `Escala vigente: ${String(storedScale.bandCount)} tramo(s) de ${String(storedScale.fromPoints)} a ${String(storedScale.toPoints)} puntos.`
            : "La categoría elegida todavía no tiene una escala guardada."}
        </Hint>
        <SelectField
          label="Categoría"
          value={category}
          onChange={setCategory}
          options={SCALE_CATEGORY_OPTIONS}
          required
          disabled={mutation.pending}
        />
        {bands.map((band, index) => (
          <Box component="fieldset" sx={{ border: 0, p: 0, m: 0, mb: 2 }} key={index}>
            <Legend>Banda {index + 1}</Legend>
            <FormGrid columns={3}>
              <FormItem>
                <NumberField
                  label="Desde (puntos)"
                  value={band.fromPoints}
                  onChange={(value) => updateBand(index, "fromPoints", value)}
                  min={0}
                  step="1"
                  required
                  disabled={mutation.pending}
                />
              </FormItem>
              <FormItem>
                <NumberField
                  label="Hasta (puntos)"
                  value={band.toPoints}
                  onChange={(value) => updateBand(index, "toPoints", value)}
                  min={0}
                  step="1"
                  required
                  disabled={mutation.pending}
                />
              </FormItem>
              <FormItem>
                <NumberField
                  label="Salario mensual"
                  hint="Importe decimal; se envía tal cual, sin convertirlo a número en el navegador."
                  value={band.monthlySalary}
                  onChange={(value) => updateBand(index, "monthlySalary", value)}
                  min={0}
                  required
                  disabled={mutation.pending}
                />
              </FormItem>
            </FormGrid>
            <Button
              className="button button-secondary"
              type="button"
              aria-label={`Quitar banda ${index + 1}`}
              disabled={mutation.pending || bands.length === 1}
              onClick={() =>
                setBands((current) => current.filter((_, position) => position !== index))
              }
            >
              Quitar
            </Button>
          </Box>
        ))}
        <Button
          className="button button-secondary"
          type="button"
          disabled={mutation.pending}
          onClick={() => setBands((current) => [...current, { ...EMPTY_BAND }])}
        >
          Agregar banda
        </Button>
        {fieldError ? <FieldError role="alert">{fieldError}</FieldError> : null}
      </FormDrawer>
    </>
  );
}

// ---------------------------------------------------------------- users

export function UserAdminPanel({ onChanged }: { onChanged: () => void }) {
  const { session } = useSession();
  const mutation = useMutation();
  const [open, setOpen] = useState(false);
  const [newEmail, setNewEmail] = useState("");
  const [newRole, setNewRole] = useState("2");
  const [newPassword, setNewPassword] = useState("");
  const [fieldError, setFieldError] = useState<string | null>(null);

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const email = newEmail.trim();
    const role = parseIntInput(newRole);
    if (email.length === 0) {
      setFieldError("Indique el correo electrónico del usuario nuevo.");
      return;
    }
    if (role === null || newPassword.length === 0) {
      setFieldError(
        role === null
          ? "Seleccione un rol para el usuario nuevo."
          : "Indique una contraseña inicial para el usuario nuevo.",
      );
      return;
    }
    setFieldError(null);
    const created = await mutation.run(
      () => createUser({ email, role, password: newPassword }),
      "Usuario creado.",
    );
    if (created) {
      setNewEmail("");
      setNewPassword("");
      onChanged();
    }
  }

  return (
    <>
      {canWrite(session, "Users.Create") ? (
        <Button className="button" type="button" onClick={() => setOpen(true)}>
          + Nuevo usuario
        </Button>
      ) : null}
      <FormDrawer
        open={open}
        title="Nuevo usuario"
        onClose={() => setOpen(false)}
        onSubmit={(event) => void submit(event)}
        pending={mutation.pending}
        saveLabel="Crear usuario"
        error={mutation.error}
        success={mutation.success}
      >
        <TextField
          label="Correo electrónico del usuario nuevo"
          value={newEmail}
          onChange={setNewEmail}
          required
          maxLength={200}
          disabled={mutation.pending}
        />
        <SelectField
          label="Rol del usuario nuevo"
          value={newRole}
          onChange={setNewRole}
          options={USER_ROLE_OPTIONS}
          required
          disabled={mutation.pending}
        />
        <PasswordField
          label="Contraseña inicial"
          hint="Se envía al servidor y no se vuelve a mostrar."
          value={newPassword}
          onChange={setNewPassword}
          disabled={mutation.pending}
        />
        {fieldError ? <FieldError role="alert">{fieldError}</FieldError> : null}
      </FormDrawer>
    </>
  );
}

export function UserRowActions({ user, onChanged }: { user: UserRow; onChanged: () => void }) {
  const { session } = useSession();
  const mutation = useMutation();
  const [open, setOpen] = useState(false);
  const [email, setEmail] = useState(user.email);
  const [role, setRole] = useState(USER_ROLE_VALUES[user.role] ?? "");
  const [status, setStatus] = useState(USER_STATUS_VALUES[user.status] ?? "1");
  const [newPassword, setNewPassword] = useState("");
  const [fieldError, setFieldError] = useState<string | null>(null);
  const offeredRole = USER_ROLE_OPTIONS.some((option) => option.value === role);
  const canEdit = canWrite(session, "Users.Update");
  const canDeactivate = canWrite(session, "Users.Delete") && user.status === "Active";

  function openEditor() {
    const roleValue = USER_ROLE_VALUES[user.role] ?? "";
    setEmail(user.email);
    setRole(USER_ROLE_OPTIONS.some((option) => option.value === roleValue) ? roleValue : "");
    setStatus(USER_STATUS_VALUES[user.status] ?? "1");
    setNewPassword("");
    setFieldError(null);
    setOpen(true);
  }

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const trimmedEmail = email.trim();
    const parsedStatus = parseIntInput(status);
    const parsedRole = role === "" ? null : parseIntInput(role);
    if (trimmedEmail.length === 0) {
      setFieldError("Indique el correo electrónico del usuario.");
      return;
    }
    if (parsedStatus === null || (role !== "" && parsedRole === null)) {
      setFieldError("Seleccione un rol y estado válidos.");
      return;
    }
    const input: UpdateUserInput = { email: trimmedEmail, status: parsedStatus };
    if (parsedRole !== null) input.role = parsedRole;
    if (newPassword !== "") input.newPassword = newPassword;
    setFieldError(null);
    const updated = await mutation.run(() => updateUser(Number(user.id), input), "Usuario actualizado.");
    if (updated) {
      setNewPassword("");
      onChanged();
    }
  }

  async function deactivate() {
    const deactivated = await mutation.run(
      () => deactivateUser(Number(user.id)),
      "Usuario desactivado.",
    );
    if (deactivated) onChanged();
  }

  return (
    <>
      <Box sx={{ display: "flex", gap: 1, flexWrap: "wrap" }}>
        {canEdit ? (
          <Button className="button button-secondary" type="button" onClick={openEditor}>
            Editar
          </Button>
        ) : null}
        {canDeactivate ? (
          <Button
            className="button button-secondary"
            type="button"
            disabled={mutation.pending}
            onClick={() => void deactivate()}
          >
            Desactivar
          </Button>
        ) : null}
        {!open ? <Feedback error={mutation.error} success={mutation.success} /> : null}
      </Box>
      {canEdit ? (
        <FormDrawer
          open={open}
          title={`Editar usuario · ${user.email}`}
          onClose={() => setOpen(false)}
          onSubmit={(event) => void submit(event)}
          pending={mutation.pending}
          saveLabel="Guardar cambios"
          error={mutation.error}
          success={mutation.success}
        >
          <FormGrid columns={2}>
            <FormItem span={2}>
              <TextField
                label="Correo electrónico"
                value={email}
                onChange={setEmail}
                required
                maxLength={200}
                disabled={mutation.pending}
              />
            </FormItem>
            <FormItem>
              <SelectField
                label="Rol"
                hint={
                  offeredRole
                    ? undefined
                    : "El rol de plataforma de este usuario no se gestiona aquí; se conserva sin cambios."
                }
                value={role}
                onChange={setRole}
                options={USER_ROLE_OPTIONS}
                disabled={mutation.pending || !offeredRole}
              />
            </FormItem>
            <FormItem>
              <SelectField
                label="Estado"
                value={status}
                onChange={setStatus}
                options={USER_STATUS_OPTIONS}
                required
                disabled={mutation.pending}
              />
            </FormItem>
            <FormItem span={2}>
              <PasswordField
                label="Nueva contraseña (opcional)"
                hint="Déjela vacía para conservar la contraseña actual; una contraseña escrita aquí no se vuelve a mostrar."
                value={newPassword}
                onChange={setNewPassword}
                disabled={mutation.pending}
              />
            </FormItem>
          </FormGrid>
          {fieldError ? <FieldError role="alert">{fieldError}</FieldError> : null}
        </FormDrawer>
      ) : null}
    </>
  );
}
