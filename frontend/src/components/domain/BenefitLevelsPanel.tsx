import Box from "@mui/material/Box";
import { FieldError, Hint } from "../ui/Text";
import { Button } from "../ui/Button";
import { Table, TableBody, TableCell, TableContainer, TableHead, TableRow } from "@mui/material";
import { useState } from "react";

import {
  createBenefitLevel,
  deactivateBenefitLevel,
  reactivateBenefitLevel,
  updateBenefitLevel,
} from "../../api/commands";
import type { BenefitLevelRow } from "../../api/domain";
import { useMutation } from "../../hooks/useMutation";
import { Banner } from "../Status";
import { FormGrid, FormItem } from "../ui/FormGrid";
import { StatusBadge } from "../ui/StatusBadge";
import { NumberField, SelectField, TextField, parseIntInput } from "../forms/Fields";
import { WritePanel } from "./Mutations";

/**
 * T4-01: tenant-scoped organizational levels used as the benefit matrix axis. Levels are
 * deactivated instead of deleted so historical assignments keep their label.
 */
export function BenefitLevelsPanel({
  levels,
  onChanged,
}: {
  levels: BenefitLevelRow[];
  onChanged: () => void;
}) {
  const mutation = useMutation();
  const [name, setName] = useState("");
  const [order, setOrder] = useState("0");
  const [editing, setEditing] = useState("");
  const [editName, setEditName] = useState("");
  const [editOrder, setEditOrder] = useState("0");
  const [errors, setErrors] = useState<Record<string, string | undefined>>({});

  async function create(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const parsedOrder = parseIntInput(order);
    const nextErrors: Record<string, string | undefined> = {};
    if (name.trim().length === 0) nextErrors.name = "El nombre del nivel es obligatorio.";
    if (parsedOrder === null) nextErrors.order = "El orden debe ser un número entero.";
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length > 0 || parsedOrder === null) return;

    const result = await mutation.run(
      () => createBenefitLevel({ name: name.trim(), order: parsedOrder }),
      "Nivel creado.",
    );
    if (result) {
      setName("");
      setOrder("0");
      onChanged();
    }
  }

  function loadForEdit(levelId: string) {
    setEditing(levelId);
    const level = levels.find((candidate) => String(candidate.id) === levelId);
    setEditName(level?.name ?? "");
    setEditOrder(level ? String(level.order) : "0");
  }

  async function save(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const levelId = parseIntInput(editing);
    const parsedOrder = parseIntInput(editOrder);
    if (levelId === null || parsedOrder === null || editName.trim().length === 0) {
      setErrors({ edit: "Seleccione un nivel e indique nombre y orden." });
      return;
    }

    const result = await mutation.run(
      () => updateBenefitLevel(levelId, { name: editName.trim(), order: parsedOrder }),
      "Nivel actualizado.",
    );
    if (result) onChanged();
  }

  async function setActive(levelId: number, active: boolean) {
    const result = await mutation.run(
      () => (active ? reactivateBenefitLevel(levelId) : deactivateBenefitLevel(levelId)),
      active
        ? "Nivel reactivado."
        : "Nivel desactivado; las asignaciones existentes conservan su etiqueta.",
    );
    if (result) onChanged();
  }

  return (
    <WritePanel
      title="Niveles organizativos"
      description="Eje de la matriz de beneficios (T4-01). Los nombres y el orden son únicos por tenant; un nivel se desactiva, nunca se borra."
      permission="Benefits.Manage"
    >
      {mutation.error ? <Banner tone="error">{mutation.error}</Banner> : null}
      {mutation.success ? <Banner tone="info">{mutation.success}</Banner> : null}

      <Box component="form" onSubmit={create} noValidate>
        <FormGrid columns={2}>
          <FormItem>
            <TextField
              label="Nivel nuevo"
              value={name}
              onChange={setName}
              required
              maxLength={200}
              error={errors.name}
              disabled={mutation.pending}
            />
          </FormItem>
          <FormItem>
            <NumberField
              label="Orden del nivel nuevo"
              hint="Orden de presentación dentro del tenant (0–999)."
              value={order}
              onChange={setOrder}
              min={0}
              max={999}
              step="1"
              error={errors.order}
              disabled={mutation.pending}
            />
          </FormItem>
        </FormGrid>
        <Button className="button" type="submit" disabled={mutation.pending}>
          Crear nivel
        </Button>
      </Box>

      <Box component="form" onSubmit={save} sx={{ mt: 2 }}>
        <FormGrid columns={2}>
          <FormItem>
            <SelectField
              label="Nivel a editar"
              value={editing}
              onChange={loadForEdit}
              options={[
                { value: "", label: "Seleccione un nivel" },
                ...levels.map((level) => ({
                  value: String(level.id),
                  label: `${level.name} · orden ${level.order}`,
                })),
              ]}
              disabled={mutation.pending}
            />
          </FormItem>
          <FormItem>
            <TextField
              label="Nombre del nivel"
              value={editName}
              onChange={setEditName}
              maxLength={200}
              disabled={mutation.pending}
            />
          </FormItem>
          <FormItem>
            <NumberField
              label="Orden del nivel"
              value={editOrder}
              onChange={setEditOrder}
              min={0}
              max={999}
              step="1"
              disabled={mutation.pending}
            />
          </FormItem>
        </FormGrid>
        {errors.edit ? <FieldError role="alert">{errors.edit}</FieldError> : null}
        <Button className="button" type="submit" disabled={mutation.pending || editing === ""}>
          Guardar nivel
        </Button>
      </Box>

      <TableContainer sx={{ mb: 2 }}>
        <Table size="small">
          <caption>Niveles del tenant</caption>
          <TableHead>
            <TableRow>
              <TableCell component="th" scope="col">
                Nivel
              </TableCell>
              <TableCell component="th" scope="col">
                Orden
              </TableCell>
              <TableCell component="th" scope="col">
                Estado
              </TableCell>
              <TableCell component="th" scope="col">
                Acción
              </TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {levels.map((level) => (
              <TableRow key={level.id}>
                <TableCell component="th" scope="row">
                  {level.name}
                </TableCell>
                <TableCell>{level.order}</TableCell>
                <TableCell>
                  <StatusBadge
                    tone={level.isActive ? "success" : "neutral"}
                    label={level.isActive ? "Activo" : "Inactivo"}
                  />
                </TableCell>
                <TableCell>
                  <Button
                    className="button button-secondary"
                    type="button"
                    disabled={mutation.pending}
                    onClick={() => void setActive(Number(level.id), !level.isActive)}
                  >
                    {level.isActive ? "Desactivar" : "Reactivar"}
                  </Button>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>
      {levels.length === 0 ? (
        <Hint>Aún no hay niveles; cree el primero para habilitar la matriz.</Hint>
      ) : null}
    </WritePanel>
  );
}
