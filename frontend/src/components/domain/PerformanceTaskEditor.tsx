import { useId, useState } from "react";

import {
  addPerformanceObjective,
  addPerformanceTask,
  deletePerformanceObjective,
  deletePerformanceTask,
  updatePerformanceObjective,
  updatePerformanceTask,
} from "../../api/commands";
import type { PerformanceDetail } from "../../api/domain";
import { Banner } from "../Status";
import { NumberField, SelectField, TextField, parseIntInput } from "../forms/Fields";

type RevisionDraft = { date: string; comment: string };

const EMPTY_REVISIONS: RevisionDraft[] = [
  { date: "", comment: "" },
  { date: "", comment: "" },
  { date: "", comment: "" },
];

/**
 * H-04: the legacy task and objective editor. It keeps the aggregate inside the draft evaluation
 * (the API rejects every write after finalize) and mirrors the legacy fields: planned dates,
 * achieved percentage, the two opinions, the improvement plan and the three dated reviews.
 */
export function PerformanceTaskEditor({
  detail,
  locked,
  onRefreshed,
}: {
  detail: PerformanceDetail;
  locked: boolean;
  onRefreshed: () => Promise<void>;
}) {
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const [objectiveId, setObjectiveId] = useState("");
  const [objectiveName, setObjectiveName] = useState("");
  const [objectiveWeight, setObjectiveWeight] = useState("0");
  const [newObjectiveName, setNewObjectiveName] = useState("");
  const [newObjectiveWeight, setNewObjectiveWeight] = useState("0");

  const [taskId, setTaskId] = useState("");
  const [description, setDescription] = useState("");
  const [startDate, setStartDate] = useState("");
  const [dueDate, setDueDate] = useState("");
  const [achieved, setAchieved] = useState("");
  const [evaluatedOpinion, setEvaluatedOpinion] = useState("");
  const [supervisorOpinion, setSupervisorOpinion] = useState("");
  const [improvementPlan, setImprovementPlan] = useState("");
  const [revisions, setRevisions] = useState<RevisionDraft[]>(EMPTY_REVISIONS);

  const [newTaskObjectiveId, setNewTaskObjectiveId] = useState("");
  const [newTaskDescription, setNewTaskDescription] = useState("");
  const [newTaskStart, setNewTaskStart] = useState("");
  const [newTaskDue, setNewTaskDue] = useState("");

  const opinionId = useId();

  const tasks = detail.objectives.flatMap((objective) =>
    objective.tasks.map((task) => ({ objective, task })),
  );

  function selectObjective(value: string) {
    setObjectiveId(value);
    const objective = detail.objectives.find((candidate) => String(candidate.id) === value);
    setObjectiveName(objective?.name ?? "");
    setObjectiveWeight(objective ? String(objective.weight) : "0");
  }

  function selectTask(value: string) {
    setTaskId(value);
    const found = tasks.find((candidate) => String(candidate.task.id) === value);
    if (!found) {
      setDescription("");
      setStartDate("");
      setDueDate("");
      setAchieved("");
      setEvaluatedOpinion("");
      setSupervisorOpinion("");
      setImprovementPlan("");
      setRevisions(EMPTY_REVISIONS);
      return;
    }

    const task = found.task;
    setDescription(task.description);
    setStartDate(task.startDate ?? "");
    setDueDate(task.dueDate ?? "");
    setAchieved(task.achievedPercent === null ? "" : String(task.achievedPercent));
    setEvaluatedOpinion(task.evaluatedOpinion ?? "");
    setSupervisorOpinion(task.supervisorOpinion ?? "");
    setImprovementPlan(task.improvementPlan ?? "");
    setRevisions(
      [1, 2, 3].map((sequence) => {
        const revision = task.revisions.find((candidate) => candidate.sequence === sequence);
        return {
          date: revision?.reviewDate ?? "",
          comment: revision?.comment ?? "",
        };
      }),
    );
  }

  async function run(action: () => Promise<unknown>, message: string) {
    setPending(true);
    setError(null);
    setSuccess(null);
    try {
      await action();
      await onRefreshed();
      setSuccess(message);
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : "No se pudo guardar el cambio.");
    } finally {
      setPending(false);
    }
  }

  function saveObjective(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const id = parseIntInput(objectiveId);
    const weight = parseIntInput(objectiveWeight);
    if (id === null || weight === null || objectiveName.trim().length === 0) {
      setError("Seleccione un objetivo e indique nombre y peso.");
      return;
    }

    void run(
      () => updatePerformanceObjective(Number(detail.id), id, { name: objectiveName.trim(), weight }),
      "Objetivo actualizado.",
    );
  }

  function createObjective(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const weight = parseIntInput(newObjectiveWeight);
    if (newObjectiveName.trim().length === 0 || weight === null) {
      setError("Indique el nombre y el peso del objetivo nuevo.");
      return;
    }

    void run(
      () => addPerformanceObjective(Number(detail.id), { name: newObjectiveName.trim(), weight }),
      "Objetivo añadido.",
    );
  }

  function removeObjective() {
    const id = parseIntInput(objectiveId);
    if (id === null) {
      setError("Seleccione un objetivo.");
      return;
    }

    void run(async () => {
      await deletePerformanceObjective(Number(detail.id), id);
      setObjectiveId("");
      setObjectiveName("");
      setObjectiveWeight("0");
    }, "Objetivo eliminado con sus tareas.");
  }

  function saveTask(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const id = parseIntInput(taskId);
    if (id === null || description.trim().length === 0) {
      setError("Seleccione una tarea e indique su descripción.");
      return;
    }

    const achievedPercent = achieved.trim() === "" ? null : parseIntInput(achieved);
    if (achieved.trim() !== "" && achievedPercent === null) {
      setError("El porcentaje logrado debe ser un número entero.");
      return;
    }

    void run(
      () =>
        updatePerformanceTask(Number(detail.id), id, {
          description: description.trim(),
          startDate: startDate === "" ? null : startDate,
          dueDate: dueDate === "" ? null : dueDate,
          achievedPercent,
          evaluatedOpinion: evaluatedOpinion.trim() === "" ? null : evaluatedOpinion.trim(),
          supervisorOpinion: supervisorOpinion.trim() === "" ? null : supervisorOpinion.trim(),
          improvementPlan: improvementPlan.trim() === "" ? null : improvementPlan.trim(),
          revisions: revisions.map((revision, index) => ({
            sequence: index + 1,
            reviewDate: revision.date === "" ? null : revision.date,
            comment: revision.comment.trim() === "" ? null : revision.comment.trim(),
          })),
        }),
      "Tarea actualizada con sus revisiones.",
    );
  }

  function createTask(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const objective = parseIntInput(newTaskObjectiveId);
    if (objective === null || newTaskDescription.trim().length === 0) {
      setError("Seleccione un objetivo e indique la descripción de la tarea.");
      return;
    }

    void run(
      () =>
        addPerformanceTask(Number(detail.id), objective, {
          description: newTaskDescription.trim(),
          startDate: newTaskStart === "" ? null : newTaskStart,
          dueDate: newTaskDue === "" ? null : newTaskDue,
        }),
      "Tarea añadida.",
    );
  }

  function removeTask() {
    const id = parseIntInput(taskId);
    if (id === null) {
      setError("Seleccione una tarea.");
      return;
    }

    void run(async () => {
      await deletePerformanceTask(Number(detail.id), id);
      setTaskId("");
    }, "Tarea eliminada.");
  }

  return (
    <div className="stack-top-lg">
      <h3 className="panel-title">Estructura de la evaluación</h3>
      <p className="field-hint">
        El legacy permitía editar objetivos y tareas mientras la evaluación estaba en borrador;
        al finalizarla queda bloqueada (DES-1).
      </p>
      {locked ? <Banner tone="info">La evaluación está finalizada: la estructura es de solo lectura.</Banner> : null}
      {error ? <Banner tone="error">{error}</Banner> : null}
      {success ? <Banner tone="info">{success}</Banner> : null}

      <form onSubmit={saveObjective}>
        <SelectField
          label="Objetivo a editar"
          value={objectiveId}
          onChange={selectObjective}
          options={[
            { value: "", label: "Seleccione un objetivo" },
            ...detail.objectives.map((objective) => ({
              value: String(objective.id),
              label: objective.name,
            })),
          ]}
          disabled={pending || locked}
        />
        <TextField
          label="Nombre del objetivo"
          value={objectiveName}
          onChange={setObjectiveName}
          maxLength={200}
          required
          disabled={pending || locked}
        />
        <NumberField
          label="Peso del objetivo"
          value={objectiveWeight}
          onChange={setObjectiveWeight}
          min={0}
          max={200}
          step="1"
          disabled={pending || locked}
        />
        <button className="button" type="submit" disabled={pending || locked}>
          Guardar objetivo
        </button>
        <button
          className="button button-secondary"
          type="button"
          onClick={removeObjective}
          disabled={pending || locked}
        >
          Eliminar objetivo
        </button>
      </form>

      <form onSubmit={createObjective}>
        <TextField
          label="Objetivo nuevo"
          value={newObjectiveName}
          onChange={setNewObjectiveName}
          maxLength={200}
          disabled={pending || locked}
        />
        <NumberField
          label="Peso del objetivo nuevo"
          value={newObjectiveWeight}
          onChange={setNewObjectiveWeight}
          min={0}
          max={200}
          step="1"
          disabled={pending || locked}
        />
        <button className="button button-secondary" type="submit" disabled={pending || locked}>
          Añadir objetivo
        </button>
      </form>

      <form onSubmit={saveTask}>
        <SelectField
          label="Tarea a editar"
          value={taskId}
          onChange={selectTask}
          options={[
            { value: "", label: "Seleccione una tarea" },
            ...tasks.map(({ objective, task }) => ({
              value: String(task.id),
              label: `${objective.name} · ${task.description}`,
            })),
          ]}
          disabled={pending || locked}
        />
        <TextField
          label="Descripción de la tarea"
          value={description}
          onChange={setDescription}
          maxLength={500}
          required
          disabled={pending || locked}
        />
        <TextField
          label="Fecha de inicio"
          type="date"
          value={startDate}
          onChange={setStartDate}
          disabled={pending || locked}
        />
        <TextField
          label="Fecha de entrega"
          type="date"
          value={dueDate}
          onChange={setDueDate}
          disabled={pending || locked}
        />
        <NumberField
          label="Porcentaje logrado"
          hint="0–100, el avance reportado en el legacy."
          value={achieved}
          onChange={setAchieved}
          min={0}
          max={100}
          step="1"
          disabled={pending || locked}
        />
        <div className="field">
          <label className="field-label" htmlFor={`${opinionId}-evaluated`}>
            Opinión del evaluado
          </label>
          <textarea
            id={`${opinionId}-evaluated`}
            className="text-input"
            rows={2}
            maxLength={255}
            value={evaluatedOpinion}
            disabled={pending || locked}
            onChange={(event) => setEvaluatedOpinion(event.target.value)}
          />
        </div>
        <div className="field">
          <label className="field-label" htmlFor={`${opinionId}-supervisor`}>
            Opinión del supervisor
          </label>
          <textarea
            id={`${opinionId}-supervisor`}
            className="text-input"
            rows={2}
            maxLength={255}
            value={supervisorOpinion}
            disabled={pending || locked}
            onChange={(event) => setSupervisorOpinion(event.target.value)}
          />
        </div>
        <div className="field">
          <label className="field-label" htmlFor={`${opinionId}-plan`}>
            Plan de mejora
          </label>
          <textarea
            id={`${opinionId}-plan`}
            className="text-input"
            rows={2}
            maxLength={255}
            value={improvementPlan}
            disabled={pending || locked}
            onChange={(event) => setImprovementPlan(event.target.value)}
          />
        </div>
        {revisions.map((revision, index) => (
          <fieldset key={index} className="field fieldset-reset">
            <legend className="field-label">Revisión {index + 1}</legend>
            <TextField
              label={`Fecha de la revisión ${index + 1}`}
              type="date"
              value={revision.date}
              onChange={(value) =>
                setRevisions((current) =>
                  current.map((item, position) =>
                    position === index ? { ...item, date: value } : item,
                  ),
                )
              }
              disabled={pending || locked}
            />
            <TextField
              label={`Comentario de la revisión ${index + 1}`}
              value={revision.comment}
              onChange={(value) =>
                setRevisions((current) =>
                  current.map((item, position) =>
                    position === index ? { ...item, comment: value } : item,
                  ),
                )
              }
              maxLength={255}
              disabled={pending || locked}
            />
          </fieldset>
        ))}
        <button className="button" type="submit" disabled={pending || locked}>
          Guardar tarea
        </button>
        <button
          className="button button-secondary"
          type="button"
          onClick={removeTask}
          disabled={pending || locked}
        >
          Eliminar tarea
        </button>
      </form>

      <form onSubmit={createTask}>
        <SelectField
          label="Objetivo de la tarea nueva"
          value={newTaskObjectiveId}
          onChange={setNewTaskObjectiveId}
          options={[
            { value: "", label: "Seleccione un objetivo" },
            ...detail.objectives.map((objective) => ({
              value: String(objective.id),
              label: objective.name,
            })),
          ]}
          disabled={pending || locked}
        />
        <TextField
          label="Descripción de la tarea nueva"
          value={newTaskDescription}
          onChange={setNewTaskDescription}
          maxLength={500}
          disabled={pending || locked}
        />
        <TextField
          label="Fecha de inicio de la tarea nueva"
          type="date"
          value={newTaskStart}
          onChange={setNewTaskStart}
          disabled={pending || locked}
        />
        <TextField
          label="Fecha de entrega de la tarea nueva"
          type="date"
          value={newTaskDue}
          onChange={setNewTaskDue}
          disabled={pending || locked}
        />
        <button className="button button-secondary" type="submit" disabled={pending || locked}>
          Añadir tarea
        </button>
      </form>
    </div>
  );
}
