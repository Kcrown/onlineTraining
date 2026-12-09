"use client";
import { useEffect, useMemo, useState } from "react";
import {
  Accordion,
  AccordionDetails,
  AccordionSummary,
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  Chip,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Divider,
  FormControl,
  FormControlLabel,
  Grid,
  InputLabel,
  LinearProgress,
  List as MuiList,
  ListItem,
  ListItemButton,
  ListItemText as MuiListItemText,
  MenuItem,
  Radio,
  RadioGroup,
  Select,
  Stack as MuiStack,
  Tab,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TablePagination,
  TableRow,
  Tabs,
  TextField,
  Typography as MuiTypography,
} from "@mui/material";
import AddOutlinedIcon from "@mui/icons-material/AddOutlined";
import AutoFixHighOutlinedIcon from "@mui/icons-material/AutoFixHighOutlined";
import CheckCircleOutlineIcon from "@mui/icons-material/CheckCircleOutlined";
import ExpandMoreIcon from "@mui/icons-material/ExpandMore";
import PreviewOutlinedIcon from "@mui/icons-material/PreviewOutlined";
import PublishOutlinedIcon from "@mui/icons-material/PublishOutlined";
import SaveOutlinedIcon from "@mui/icons-material/SaveOutlined";
import ScenarioFlowCanvas, {
  type CanvasPosition,
} from "@/components/scenario-flow-canvas";
import { useToast } from "@/components/providers";
import type { Connection } from "@xyflow/react";

function Stack({ sx, justifyContent, alignItems, ...props }: any) {
  return <MuiStack {...props} sx={{ justifyContent, alignItems, ...sx }} />;
}
function Typography({ sx, display, ...props }: any) {
  return <MuiTypography {...props} sx={{ display, ...sx }} />;
}
function ListItemText({ primary, primaryTypographyProps, ...props }: any) {
  return (
    <MuiListItemText
      {...props}
      primary={
        <MuiTypography
          variant={primaryTypographyProps?.variant}
          color={primaryTypographyProps?.color}
        >
          {primary}
        </MuiTypography>
      }
    />
  );
}
function List(props: any) {
  return <MuiList {...props} />;
}

type Issue = { path: string; message: string };
type Validation = { isValid: boolean; errors: Issue[]; warnings: Issue[] };
const validationArea = (path: string) => {
  if (path.startsWith("scenario.")) return "Scenario setup";
  if (path.startsWith("measurements")) return "Scenario measures";
  if (path.includes(".evaluation")) return "State assessment";
  if (path.includes(".interaction")) return "State options";
  if (path.startsWith("states")) return "State configuration";
  if (path.startsWith("transitions")) return "Visual designer · transitions";
  if (path === "schemaVersion") return "Advanced JSON · schema version";
  return "Scenario definition";
};
const validationHint = (path: string) =>
  path.startsWith("transitions.incoming.")
    ? "Check that this state can be reached from the configured start state."
    : `Location: ${path}`;
type Measurement = { id?: string; name?: string; description?: string };
type AssessmentAssignment = {
  measurementId?: string;
  weight?: number;
  criteria?: string[];
};
type CriticalRule = {
  id?: string;
  description?: string;
  onFailure?: string;
};
type State = {
  id?: string;
  name?: string;
  objective?: string;
  type?: string;
  interaction?: { mode?: string; prompt?: string };
  aiPersona?: { emotion?: string; context?: string; role?: string };
  evaluation?: {
    measurements?: AssessmentAssignment[];
    criticalRules?: CriticalRule[];
  };
  retryPolicy?: { maxAttempts?: number; variationInstruction?: string };
};
type Transition = {
  id?: string;
  fromStateId?: string;
  toStateId?: string;
  condition?: { type?: string; minimumScore?: number };
};
type Definition = {
  scenario?: {
    id?: string;
    name?: string;
    version?: string;
    description?: string;
    startStateId?: string;
  };
  measurements?: Measurement[];
  states?: State[];
  transitions?: Transition[];
  editor?: { positions?: Record<string, CanvasPosition> };
  [key: string]: unknown;
};
type Draft = {
  draftId: string;
  definition: Definition;
  validation: Validation;
};
type Summary = {
  draftId: string;
  updatedAtUtc: string;
  scenarioId?: string;
  scenarioName?: string;
  version?: string;
  isValid: boolean;
  errorCount: number;
  warningCount: number;
};
type PublishedSummary = {
  scenarioId: string;
  name: string;
  version: string;
  description?: string | null;
};
async function api<T>(path: string, options?: RequestInit): Promise<T> {
  const r = await fetch(path, {
    credentials: "include",
    ...options,
    headers: { "Content-Type": "application/json", ...options?.headers },
  });
  const b = await r.json().catch(() => ({}));
  if (!r.ok) {
    if (r.status === 409 && b.status === "AlreadyPublished")
      throw new Error(
        `Scenario ${b.scenarioId} version ${b.version} is already published. Change the scenario ID or version, save, then publish again.`,
      );
    throw new Error(b.message || `Request failed (${r.status}).`);
  }
  return b as T;
}
const autoLayout = (states: State[]) =>
  Object.fromEntries(
    states
      .filter((x) => x.id)
      .map((x, i) => [x.id!, { x: (i % 3) * 290, y: Math.floor(i / 3) * 230 }]),
  );
const nextTransitionId = (items: Transition[]) => {
  let n = 1;
  const ids = new Set(items.map((x) => x.id));
  while (ids.has(`T${String(n).padStart(2, "0")}`)) n++;
  return `T${String(n).padStart(2, "0")}`;
};
function Tree({
  name,
  value,
  level = 0,
}: {
  name?: string;
  value: unknown;
  level?: number;
}) {
  if (value === null || typeof value !== "object")
    return (
      <Box
        component="span"
        sx={{
          fontFamily: "ui-monospace,monospace",
          fontSize: 12,
          color: typeof value === "string" ? "success.dark" : "secondary.dark",
        }}
      >
        {name && (
          <Box component="span" sx={{ color: "text.primary" }}>
            {name}:{" "}
          </Box>
        )}
        {JSON.stringify(value)}
      </Box>
    );
  const items = Array.isArray(value)
    ? value.map((v, i) => [String(i), v] as const)
    : Object.entries(value as Record<string, unknown>);
  const label = Array.isArray(value)
    ? "[" + items.length + "]"
    : items.length + " properties";
  return (
    <Box
      component="details"
      open={level < 1}
      sx={{
        ml: level ? 1.5 : 0,
        "& > summary": {
          cursor: "pointer",
          color: "primary.dark",
          fontFamily: "ui-monospace,monospace",
          fontSize: 12,
        },
      }}
    >
      <summary>
        {name ? name + ": " : ""}
        {label}
      </summary>
      <Stack
        spacing={0.3}
        sx={{ pl: 1, borderLeft: 1, borderColor: "divider" }}
      >
        {items.map(([k, v]) => (
          <Tree key={k} name={k} value={v} level={level + 1} />
        ))}
      </Stack>
    </Box>
  );
}

export default function DesignerWorkspace() {
  const { showToast } = useToast();
  const [draftId, setDraftId] = useState("");
  const [drafts, setDrafts] = useState<Summary[]>([]);
  const [text, setText] = useState("");
  const [lastValidDefinition, setLastValidDefinition] =
    useState<Definition>();
  const [validation, setValidation] = useState<Validation>();
  const [selectedId, setSelectedId] = useState<string>();
  const [error, setError] = useState<string>();
  const [newOpen, setNewOpen] = useState(false);
  const [newId, setNewId] = useState("");
  const [newName, setNewName] = useState("");
  const [newVersion, setNewVersion] = useState("1.0.0");
  const [newDescription, setNewDescription] = useState("");
  const [newPattern, setNewPattern] = useState("blank");
  const [published, setPublished] = useState<PublishedSummary[]>([]);
  const [scenarioLibraryTab, setScenarioLibraryTab] = useState(0);
  const [draftPage, setDraftPage] = useState(0);
  const [publishedPage, setPublishedPage] = useState(0);
  const [publishedView, setPublishedView] = useState<Definition>();
  const [publishedSelectedId, setPublishedSelectedId] = useState<string>();
  const [advanced, setAdvanced] = useState(false);
  const [raw, setRaw] = useState(false);
  const [workspaceTab, setWorkspaceTab] = useState(0);
  const [stateEditorTab, setStateEditorTab] = useState(0);
  const [selectedMeasureId, setSelectedMeasureId] = useState<string>();
  const [selectedAssessmentMeasureId, setSelectedAssessmentMeasureId] =
    useState<string>();
  const [selectedCriticalRuleId, setSelectedCriticalRuleId] = useState<string>();
  const [measureToDelete, setMeasureToDelete] = useState<Measurement>();
  const setMessage = (next: string) => showToast(next);
  const parsedDefinition = useMemo(() => {
    try {
      return text ? (JSON.parse(text) as Definition) : undefined;
    } catch {
      return undefined;
    }
  }, [text]);
  const definition = parsedDefinition ?? lastValidDefinition;
  const rawJsonInvalid = Boolean(text && !parsedDefinition);
  const measures = definition?.measurements ?? [];
  const selectedMeasure = measures.find(
    (measure) => measure.id === selectedMeasureId,
  );
  const states = definition?.states ?? [];
  const transitions = definition?.transitions ?? [];
  const selected = states.find((x) => x.id === selectedId);
  const selectedAssignments = selected?.evaluation?.measurements ?? [];
  const selectedCriticalRules = selected?.evaluation?.criticalRules ?? [];
  const selectedAssessment = selectedAssignments.find(
    (assignment) => assignment.measurementId === selectedAssessmentMeasureId,
  );
  const selectedCriticalRule = selectedCriticalRules.find(
    (rule) => rule.id === selectedCriticalRuleId,
  );
  const selectedWeightTotal = selectedAssignments.reduce(
    (total, assignment) => total + (Number(assignment.weight) || 0),
    0,
  );
  const hasInvalidAssessmentWeight = states.some((state) => {
    const assignments = state.evaluation?.measurements ?? [];
    const total = assignments.reduce(
      (weight, assignment) => weight + (Number(assignment.weight) || 0),
      0,
    );
    return state.type === "interaction" && total !== 100;
  });
  const positions = definition?.editor?.positions ?? {};
  const readiness = Math.max(
    0,
    Math.min(
      100,
      definition
        ? 100 -
            (validation?.errors.length ?? 0) * 25 -
            (validation?.warnings.length ?? 0) * 7
        : 0,
    ),
  );
  const list = async () => {
    const [nextDrafts, nextPublished] = await Promise.all([
      api<Summary[]>("/api/scenario-drafts"),
      api<PublishedSummary[]>("/api/designer/published-scenarios"),
    ]);
    setDrafts(nextDrafts);
    setPublished(nextPublished);
  };
  useEffect(() => {
    list().catch((e) => setError(e.message));
  }, []);
  useEffect(() => {
    if (parsedDefinition) setLastValidDefinition(parsedDefinition);
  }, [parsedDefinition]);
  useEffect(() => {
    setSelectedMeasureId((current) =>
      measures.some((measure) => measure.id === current)
        ? current
        : measures[0]?.id,
    );
  }, [definition]);
  useEffect(() => {
    setSelectedAssessmentMeasureId((current) =>
      selectedAssignments.some((assignment) => assignment.measurementId === current)
        ? current
        : selectedAssignments[0]?.measurementId,
    );
    setSelectedCriticalRuleId((current) =>
      selectedCriticalRules.some((rule) => rule.id === current)
        ? current
        : selectedCriticalRules[0]?.id,
    );
  }, [selectedId, text]);
  const write = (v: Definition) => {
    setLastValidDefinition(v);
    setText(JSON.stringify(v, null, 2));
  };
  const apply = (d: Draft, msg: string) => {
    setDraftId(d.draftId);
    write(d.definition);
    setValidation(d.validation);
    setSelectedId(d.definition.scenario?.startStateId);
    setSelectedMeasureId(d.definition.measurements?.[0]?.id);
    setMessage(msg);
    setError(undefined);
  };
  const update = (fn: (d: Definition) => Definition) =>
    definition && write(fn(structuredClone(definition)));
  const clone = async (source: { draftId?: string; scenarioId: string; scenarioName: string; version: string; published?: boolean }) => {
    const scenarioId = `${source.scenarioId}_CLONE`;
    const scenarioName = `${source.scenarioName} Clone`;
    const version = source.published ? "1.0.0" : source.version;
    const draftId = `${source.draftId || source.scenarioId}_clone_${Date.now()}`
      .replaceAll(/[^A-Za-z0-9_-]+/g, "_");
    const draft = await api<Draft>("/api/scenario-drafts/clone", {
      method: "POST",
      body: JSON.stringify({ draftId, scenarioId, scenarioName, version, sourceDraftId: source.published ? null : source.draftId, sourceScenarioId: source.published ? source.scenarioId : null, sourceVersion: source.published ? source.version : null }),
    });
    apply(draft, "Draft clone created.");
    await list();
  };
  const createBlankDraft = async () => {
    const suffix = Date.now();
    const internalDraftId = `new-draft-${suffix}`;
    const scenarioName = "New scenario";
    const scenarioId = `NEW_SCENARIO_${suffix}`;
    const draft = await api<Draft>("/api/scenario-drafts", {
      method: "POST",
      body: JSON.stringify({ draftId: internalDraftId, definition: { schemaVersion: "0.1.0", scenario: { id: scenarioId, name: scenarioName, version: "1.0.0", status: "draft" }, measurements: [], states: [], transitions: [] } }),
    });
    apply(draft, "Blank draft created.");
    await list();
  };
  const viewPublished = async (scenarioId: string, version: string) => {
    const definition = await api<Definition>(
      `/api/scenarios/${encodeURIComponent(scenarioId)}/versions/${encodeURIComponent(version)}`,
    );
    setPublishedView(definition);
    setPublishedSelectedId(definition.scenario?.startStateId);
  };
  const meta = (
    key: "name" | "id" | "version" | "description",
    value: string,
  ) => update((d) => ({ ...d, scenario: { ...d.scenario, [key]: value } }));
  const addMeasure = () => {
    if (!definition) return;
    const count = measures.length + 1;
    const id = `MEASURE_${count}`;
    update((d) => {
      return {
        ...d,
        measurements: [
          ...(d.measurements ?? []),
          {
            id,
            name: `Measure ${count}`,
            description: "Describe what this assesses.",
          },
        ],
      };
    });
    setSelectedMeasureId(id);
  };
  const updateMeasure = (
    id: string,
    field: "id" | "name" | "description",
    value: string,
  ) =>
    update((d) => ({
      ...d,
      measurements: (d.measurements ?? []).map((measure) =>
        measure.id === id ? { ...measure, [field]: value } : measure,
      ),
    }));
  const removeMeasure = (id: string) => {
    const nextMeasureId = measures.find((measure) => measure.id !== id)?.id;
    update((d) => ({
      ...d,
      measurements: (d.measurements ?? []).filter(
        (measure) => measure.id !== id,
      ),
      states: (d.states ?? []).map((state) => ({
        ...state,
        evaluation: {
          ...state.evaluation,
          measurements: (state.evaluation?.measurements ?? []).filter(
            (measure) => measure.measurementId !== id,
          ),
        },
      })),
    }));
    setSelectedMeasureId(nextMeasureId);
  };
  const updateStateAssessment = (
    measurementId: string,
    changes: Partial<AssessmentAssignment>,
  ) =>
    update((d) => ({
      ...d,
      states: (d.states ?? []).map((state) =>
        state.id === selectedId
          ? {
              ...state,
              evaluation: {
                ...state.evaluation,
                measurements: (state.evaluation?.measurements ?? []).map(
                  (assignment) =>
                    assignment.measurementId === measurementId
                      ? { ...assignment, ...changes }
                      : assignment,
                ),
              },
            }
          : state,
      ),
    }));
  const addStateAssessment = (measurementId: string) =>
    update((d) => ({
      ...d,
      states: (d.states ?? []).map((state) =>
        state.id === selectedId
          ? {
              ...state,
              evaluation: {
                ...state.evaluation,
                measurements: [
                  ...(state.evaluation?.measurements ?? []),
                  {
                    measurementId,
                    weight: 0,
                    criteria: ["Describe the evidence to assess."],
                  },
                ],
              },
            }
          : state,
      ),
    }));
  const removeStateAssessment = (measurementId: string) =>
    update((d) => ({
      ...d,
      states: (d.states ?? []).map((state) =>
        state.id === selectedId
          ? {
              ...state,
              evaluation: {
                ...state.evaluation,
                measurements: (state.evaluation?.measurements ?? []).filter(
                  (assignment) => assignment.measurementId !== measurementId,
                ),
              },
            }
          : state,
      ),
    }));
  const addCriticalRule = () => {
    const id = `CRITICAL_RULE_${selectedCriticalRules.length + 1}`;
    update((d) => ({
      ...d,
      states: (d.states ?? []).map((state) =>
        state.id === selectedId
          ? {
              ...state,
              evaluation: {
                ...state.evaluation,
                criticalRules: [
                  ...(state.evaluation?.criticalRules ?? []),
                  {
                    id,
                    description: "Describe the prohibited behaviour.",
                    onFailure: "retry_then_needs_review",
                  },
                ],
              },
            }
          : state,
      ),
    }));
    return id;
  };
  const updateCriticalRule = (id: string, changes: Partial<CriticalRule>) =>
    update((d) => ({
      ...d,
      states: (d.states ?? []).map((state) =>
        state.id === selectedId
          ? {
              ...state,
              evaluation: {
                ...state.evaluation,
                criticalRules: (state.evaluation?.criticalRules ?? []).map(
                  (rule) => (rule.id === id ? { ...rule, ...changes } : rule),
                ),
              },
            }
          : state,
      ),
    }));
  const removeCriticalRule = (id: string) =>
    update((d) => ({
      ...d,
      states: (d.states ?? []).map((state) =>
        state.id === selectedId
          ? {
              ...state,
              evaluation: {
                ...state.evaluation,
                criticalRules: (state.evaluation?.criticalRules ?? []).filter(
                  (rule) => rule.id !== id,
                ),
              },
            }
          : state,
      ),
    }));
  const execute = async (fn: () => Promise<void>) => {
    try {
      setError(undefined);
      await fn();
    } catch (e) {
      const message =
        e instanceof Error ? e.message : "The action could not be completed.";
      setError(message);
      showToast(message, "error");
    }
  };
  const load = async (id: string) =>
    apply(
      await api<Draft>(`/api/scenario-drafts/${encodeURIComponent(id)}`),
      "Draft loaded.",
    );
  const save = async () => {
    if (!parsedDefinition)
      throw new Error(
        "Fix the invalid JSON in Advanced JSON before saving this draft.",
      );
    if (!definition || !draftId)
      throw new Error("Select or create a draft first.");
    if (hasInvalidAssessmentWeight)
      throw new Error(
        "Each state with assigned measures must have a total assessment weight of 100 before it can be saved.",
      );
    const d = await api<Draft>(
      `/api/scenario-drafts/${encodeURIComponent(draftId)}`,
      { method: "PUT", body: JSON.stringify({ definition }) },
    );
    apply(
      d,
      d.validation.isValid
        ? "Draft saved and valid."
        : "Draft saved. Resolve validation issues before publishing.",
    );
    await list();
  };
  const create = async () => {
    if (!newId.trim()) throw new Error("Enter a Draft ID.");
    const requestedDraftId = newId.trim();
    const template = await api<Definition>(
      "/api/scenario-templates/angry-customer",
    );
    const generatedScenarioId = requestedDraftId
      .replace(/[^A-Za-z0-9]+/g, "_")
      .replace(/^_+|_+$/g, "")
      .toUpperCase();
    const definition: Definition = {
      ...template,
      scenario: {
        ...template.scenario,
        id: generatedScenarioId || "NEW_SCENARIO",
        name: newName.trim() || requestedDraftId.replace(/[-_]+/g, " "),
        version: newVersion.trim() || "1.0.0",
        description:
          newDescription.trim() ||
          "New scenario draft. Describe the intended training outcome.",
        startStateId:
          newPattern === "blank" ? undefined : template.scenario?.startStateId,
      },
      states: newPattern === "blank" ? [] : template.states,
      transitions: newPattern === "blank" ? [] : template.transitions,
    };
    const d = await api<Draft>("/api/scenario-drafts", {
      method: "POST",
      body: JSON.stringify({ draftId: requestedDraftId, definition }),
    });
    apply(
      d,
      "Draft created. Its metadata is ready to edit; add or modify states, then save your changes.",
    );
    setNewOpen(false);
    setNewId("");
    setNewName("");
    setNewVersion("1.0.0");
    setNewDescription("");
    setNewPattern("blank");
    await list();
  };
  const loadReferenceTemplate = async () => {
    const template = await api<Definition>(
      "/api/scenario-templates/angry-customer",
    );
    setDraftId("");
    write(template);
    setValidation(undefined);
    setSelectedId(template.scenario?.startStateId);
    setMessage("Reference template loaded. Use New to save it as a draft.");
  };
  const deleteDraft = async (targetDraftId = draftId) => {
    if (
      !targetDraftId ||
      !window.confirm(`Delete draft '${targetDraftId}'? This cannot be undone.`)
    )
      return;
    await api<void>(`/api/scenario-drafts/${encodeURIComponent(targetDraftId)}`, {
      method: "DELETE",
    });
    if (targetDraftId === draftId) {
      setDraftId("");
      setText("");
      setValidation(undefined);
    }
    setSelectedId(undefined);
    setMessage("Draft deleted.");
    await list();
  };
  const deleteSelectedState = () => {
    if (
      !selectedId ||
      !window.confirm(
        `Delete state '${selectedId}' and all connected transitions?`,
      )
    )
      return;
    const removedId = selectedId;
    update((d) => {
      const remaining = (d.states ?? []).filter(
        (state) => state.id !== removedId,
      );
      return {
        ...d,
        scenario: {
          ...d.scenario,
          startStateId:
            d.scenario?.startStateId === removedId
              ? remaining[0]?.id
              : d.scenario?.startStateId,
        },
        states: remaining,
        transitions: (d.transitions ?? []).filter(
          (transition) =>
            transition.fromStateId !== removedId &&
            transition.toStateId !== removedId,
        ),
      };
    });
    setSelectedId(undefined);
    setMessage(
      "State and connected transitions removed. Save the draft to retain this change.",
    );
  };
  function addState() {
    if (!definition)
      return setError("Create or select a draft before adding a state.");
    const measurementId = definition.measurements?.[0]?.id;
    if (!measurementId)
      return setError(
        "A scenario needs at least one measurement before an interaction state can be added.",
      );
    let n = states.length + 1,
      id = `S${String(n).padStart(2, "0")}_NEW`;
    while (states.some((x) => x.id === id)) {
      n++;
      id = `S${String(n).padStart(2, "0")}_NEW`;
    }
    const prior = selectedId || states.at(-1)?.id;
    const state: State = {
      id,
      name: "New interaction",
      type: "interaction",
      objective: "Describe the learning objective for this state.",
      interaction: { mode: "free_text", prompt: "Respond to the customer." },
      aiPersona: {
        role: "Customer",
        emotion: "Neutral",
        context: "Describe the customer situation.",
      },
      evaluation: {
        measurements: [
          {
            measurementId,
            weight: 100,
            criteria: ["Define the expected evidence."],
          },
        ],
        criticalRules: [],
      },
      retryPolicy: {
        maxAttempts: 3,
        variationInstruction: "Vary wording while retaining the objective.",
      },
    };
    update((d) => ({
      ...d,
      scenario: { ...d.scenario, startStateId: d.scenario?.startStateId || id },
      states: [...(d.states ?? []), state],
      transitions: prior
        ? [
            ...(d.transitions ?? []),
            {
              id: nextTransitionId(d.transitions ?? []),
              fromStateId: prior,
              toStateId: id,
              condition: { type: "score_threshold", minimumScore: 70 },
            },
          ]
        : d.transitions,
      editor: {
        ...d.editor,
        positions: {
          ...(d.editor?.positions ?? {}),
          [id]: {
            x: ((d.states?.length ?? 0) % 3) * 290,
            y: Math.floor((d.states?.length ?? 0) / 3) * 230,
          },
        },
      },
    }));
    setSelectedId(id);
    setMessage(`Added ${id}. Save the draft when ready.`);
  }
  function connection(c: Connection) {
    const a = c.source,
      b = c.target;
    if (
      !a ||
      !b ||
      a === "END" ||
      a === b ||
      !states.some((x) => x.id === a) ||
      (b !== "END" && !states.some((x) => x.id === b))
    )
      return;
    if (transitions.some((x) => x.fromStateId === a && x.toStateId === b))
      return setMessage("That transition already exists.");
    update((d) => ({
      ...d,
      transitions: [
        ...(d.transitions ?? []),
        {
          id: nextTransitionId(d.transitions ?? []),
          fromStateId: a,
          toStateId: b,
          condition: { type: "score_threshold", minimumScore: 70 },
        },
      ],
    }));
    setMessage(`Created a transition from ${a} to ${b}.`);
  }
  useEffect(() => {
    const connect = (e: Event) =>
      connection((e as CustomEvent<Connection>).detail);
    const score = (e: Event) => {
      const x = (e as CustomEvent<{ id: string; minimumScore: number }>).detail;
      if (x.minimumScore >= 0 && x.minimumScore <= 100)
        update((d) => ({
          ...d,
          transitions: (d.transitions ?? []).map((t) =>
            t.id === x.id
              ? {
                  ...t,
                  condition: {
                    ...t.condition,
                    type: t.condition?.type || "score_threshold",
                    minimumScore: x.minimumScore,
                  },
                }
              : t,
          ),
        }));
    };
    const remove = (e: Event) => {
      const id = (e as CustomEvent<{ id: string }>).detail.id;
      update((d) => ({
        ...d,
        transitions: (d.transitions ?? []).filter((t) => t.id !== id),
      }));
      setMessage("Transition removed. Save and validate the draft when ready.");
    };
    window.addEventListener("scenario-flow-connect", connect);
    window.addEventListener("scenario-flow-update-transition", score);
    window.addEventListener("scenario-flow-delete-transition", remove);
    return () => {
      window.removeEventListener("scenario-flow-connect", connect);
      window.removeEventListener("scenario-flow-update-transition", score);
      window.removeEventListener("scenario-flow-delete-transition", remove);
    };
  }, [text]);
  const validationIssues =
    validation &&
    (validation.errors.length > 0 || validation.warnings.length > 0) ? (
      <Stack spacing={1}>
        {validation.errors.map((issue, index) => (
          <Alert
            key={`error-${index}`}
            severity="error"
            variant="filled"
            icon={false}
          >
            <Typography variant="body2" sx={{ fontWeight: 700 }}>
              {validationArea(issue.path)}
            </Typography>
            <Typography variant="body2">{issue.message}</Typography>
            <Typography variant="caption">{validationHint(issue.path)}</Typography>
          </Alert>
        ))}
        {validation.warnings.map((issue, index) => (
          <Alert key={`warning-${index}`} severity="warning" icon={false}>
            <Typography variant="body2" sx={{ fontWeight: 700 }}>
              {validationArea(issue.path)}
            </Typography>
            <Typography variant="body2">{issue.message}</Typography>
            <Typography variant="caption">{validationHint(issue.path)}</Typography>
          </Alert>
        ))}
      </Stack>
    ) : null;
  if (publishedView) {
    const publishedStates = publishedView.states ?? [];
    const publishedSelected = publishedStates.find((state) => state.id === publishedSelectedId);
    const publishedAssignments = publishedSelected?.evaluation?.measurements ?? [];
    const publishedRules = publishedSelected?.evaluation?.criticalRules ?? [];
    return (
      <Stack spacing={2.5}>
        <Stack direction="row" justifyContent="space-between" alignItems="start">
          <Box>
            <Typography variant="overline" color="primary.main">Published scenario</Typography>
            <Typography variant="h4">{publishedView.scenario?.name || "Unnamed scenario"}</Typography>
            <Typography color="text.secondary">
              {publishedView.scenario?.id} · Version {publishedView.scenario?.version}
            </Typography>
          </Box>
          <Stack direction="row" spacing={1}>
            <Chip label="Read only" color="success" />
            <Button onClick={() => { setPublishedView(undefined); setPublishedSelectedId(undefined); }}>Back to scenarios</Button>
            <Button variant="contained" onClick={() => execute(() => clone({ scenarioId: publishedView.scenario?.id || "SCENARIO", scenarioName: publishedView.scenario?.name || "Scenario", version: publishedView.scenario?.version || "1.0.0", published: true }))}>Clone to draft</Button>
          </Stack>
        </Stack>
        <Card><CardContent><Typography variant="subtitle2">Scenario description</Typography><Typography color="text.secondary" sx={{ mt: 0.5 }}>{publishedView.scenario?.description || "No description provided."}</Typography></CardContent></Card>
        <Grid container spacing={2.5}>
          <Grid size={{ xs: 12, lg: 9 }}>
            <Card><CardContent><Typography variant="h6" sx={{ mb: 2 }}>Visual workflow</Typography><ScenarioFlowCanvas states={publishedStates} transitions={publishedView.transitions ?? []} positions={publishedView.editor?.positions ?? {}} selectedId={publishedSelectedId} onSelect={setPublishedSelectedId} onPositionsChange={() => undefined} /></CardContent></Card>
          </Grid>
          <Grid size={{ xs: 12, lg: 3 }}>
            <Card><CardContent><Typography variant="h6">State detail</Typography>{publishedSelected ? <Stack spacing={1.25} sx={{ mt: 1.5 }}><Typography variant="subtitle2">{publishedSelected.name || publishedSelected.id}</Typography><Typography variant="body2"><b>State ID:</b> {publishedSelected.id}</Typography><Typography variant="body2"><b>Objective:</b> {publishedSelected.objective || "—"}</Typography><Typography variant="body2"><b>Trainee prompt:</b> {publishedSelected.interaction?.prompt || "—"}</Typography><Divider /><Typography variant="subtitle2">Assessment measures</Typography>{publishedAssignments.map((assignment) => <Typography key={assignment.measurementId} variant="body2">{publishedView.measurements?.find((measure) => measure.id === assignment.measurementId)?.name || assignment.measurementId} · {assignment.weight ?? 0}%<br />{(assignment.criteria ?? []).join("; ")}</Typography>)}<Divider /><Typography variant="subtitle2">Critical rules</Typography>{publishedRules.length ? publishedRules.map((rule) => <Typography key={rule.id} variant="body2"><b>{rule.id}</b>: {rule.description}</Typography>) : <Typography variant="body2" color="text.secondary">No critical rules configured.</Typography>}<Divider /><Typography variant="subtitle2">Retry policy</Typography><Typography variant="body2">Maximum attempts: {publishedSelected.retryPolicy?.maxAttempts ?? "—"}</Typography><Typography variant="body2">{publishedSelected.retryPolicy?.variationInstruction || "No variation instruction."}</Typography><Divider /><Typography variant="subtitle2">AI persona</Typography><Typography variant="body2">{publishedSelected.aiPersona?.role || "Customer"} · {publishedSelected.aiPersona?.emotion || "—"}</Typography><Typography variant="body2">{publishedSelected.aiPersona?.context || "—"}</Typography></Stack> : <Typography color="text.secondary" sx={{ mt: 1 }}>Select a state in the canvas.</Typography>}</CardContent></Card>
          </Grid>
        </Grid>
      </Stack>
    );
  }
  if (!draftId) {
    return (
      <Stack spacing={2.5}>
        <Box>
          <Typography variant="overline" color="primary.main">Expert portal</Typography>
          <Typography variant="h4">Scenario workspace</Typography>
          <Typography color="text.secondary">
            Open a draft to edit it, or clone a draft or published scenario into a new draft.
          </Typography>
        </Box>
        <Card>
          <CardContent>
            <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ mb: 2 }}>
              <Typography variant="h6">Scenario library</Typography>
              <Stack direction="row" spacing={1}>
                <Button size="small" variant="contained" startIcon={<AddOutlinedIcon />} onClick={() => execute(createBlankDraft)}>New draft</Button>
                <Button size="small" onClick={() => execute(list)}>Refresh</Button>
              </Stack>
            </Stack>
            <Tabs value={scenarioLibraryTab} onChange={(_, value) => setScenarioLibraryTab(value)} sx={{ mb: 2 }}>
              <Tab label={`Draft scenarios (${drafts.length})`} />
              <Tab label={`Published scenarios (${published.length})`} />
            </Tabs>
            {scenarioLibraryTab === 0 ? (
              <>
                <TableContainer><Table size="small"><TableHead><TableRow><TableCell>Scenario</TableCell><TableCell>Scenario ID</TableCell><TableCell>Version</TableCell><TableCell>Last updated</TableCell><TableCell>Readiness</TableCell><TableCell align="right">Actions</TableCell></TableRow></TableHead><TableBody>
                  {drafts.slice(draftPage * 10, draftPage * 10 + 10).map((draft) => <TableRow key={draft.draftId} hover><TableCell>{draft.scenarioName || "Unnamed scenario"}</TableCell><TableCell>{draft.scenarioId || "—"}</TableCell><TableCell>{draft.version || "—"}</TableCell><TableCell>{new Date(draft.updatedAtUtc).toLocaleString()}</TableCell><TableCell><Chip size="small" color={draft.isValid ? "success" : "warning"} label={draft.isValid ? "Ready to publish" : `${draft.errorCount} errors`} /></TableCell><TableCell align="right"><Button size="small" onClick={() => execute(() => load(draft.draftId))}>Open</Button><Button size="small" onClick={() => execute(() => clone({ draftId: draft.draftId, scenarioId: draft.scenarioId || "SCENARIO", scenarioName: draft.scenarioName || "Scenario", version: draft.version || "0.1.0" }))}>Clone</Button><Button size="small" color="error" onClick={() => execute(() => deleteDraft(draft.draftId))}>Delete</Button></TableCell></TableRow>)}
                  {!drafts.length && <TableRow><TableCell colSpan={6} align="center">No drafts yet. Clone a published scenario to begin.</TableCell></TableRow>}
                </TableBody></Table></TableContainer>
                <TablePagination component="div" count={drafts.length} page={draftPage} onPageChange={(_, page) => setDraftPage(page)} rowsPerPage={10} rowsPerPageOptions={[10]} />
              </>
            ) : (
              <>
                <TableContainer><Table size="small"><TableHead><TableRow><TableCell>Scenario</TableCell><TableCell>Version</TableCell><TableCell>Description</TableCell><TableCell align="right">Actions</TableCell></TableRow></TableHead><TableBody>
                  {published.slice(publishedPage * 10, publishedPage * 10 + 10).map((scenario) => <TableRow key={`${scenario.scenarioId}-${scenario.version}`} hover><TableCell>{scenario.name}</TableCell><TableCell>{scenario.version}</TableCell><TableCell>{scenario.description || "—"}</TableCell><TableCell align="right"><Button size="small" onClick={() => execute(() => viewPublished(scenario.scenarioId, scenario.version))}>View</Button><Button size="small" onClick={() => execute(() => clone({ scenarioId: scenario.scenarioId, scenarioName: scenario.name, version: scenario.version, published: true }))}>Clone to draft</Button></TableCell></TableRow>)}
                  {!published.length && <TableRow><TableCell colSpan={4} align="center">No published scenarios yet.</TableCell></TableRow>}
                </TableBody></Table></TableContainer>
                <TablePagination component="div" count={published.length} page={publishedPage} onPageChange={(_, page) => setPublishedPage(page)} rowsPerPage={10} rowsPerPageOptions={[10]} />
              </>
            )}
          </CardContent>
        </Card>
      </Stack>
    );
  }
  return (
    <>
      <Grid container spacing={2.5}>
        <Grid size={{ xs: 12 }}>
          <Stack spacing={2.5}>
            <Card>
              <CardContent>
                <Stack
                  direction={{ xs: "column", lg: "row" }}
                  justifyContent="space-between"
                  alignItems={{ lg: "center" }}
                  spacing={2}
                >
                  <Box>
                    <Typography variant="overline" color="primary.main">
                      Designer toolbar
                    </Typography>
                    <Typography variant="h6">
                      {definition?.scenario?.name || "Unnamed scenario"}
                    </Typography>
                    <Stack
                      direction="row"
                      spacing={1}
                      alignItems="center"
                      sx={{ mt: 0.5 }}
                    >
                      <Typography variant="body2" color="text.secondary">
                        Draft workspace
                      </Typography>
                      <Chip
                        size="small"
                        label={`${readiness}% readiness`}
                        color={
                          validation?.errors.length
                            ? "error"
                            : validation?.warnings.length
                              ? "warning"
                              : "success"
                        }
                      />
                      <Box sx={{ width: 150 }}>
                        <LinearProgress
                          variant="determinate"
                          value={readiness}
                          color={
                            validation?.errors.length
                              ? "error"
                              : validation?.warnings.length
                                ? "warning"
                                : "success"
                          }
                          sx={{ height: 8, borderRadius: 4 }}
                        />
                      </Box>
                    </Stack>
                  </Box>
                  <Stack
                    direction="row"
                    spacing={1}
                    sx={{ flexWrap: "wrap", rowGap: 1 }}
                  >
                    <Button
                      size="small"
                      variant="outlined"
                      onClick={() => {
                        setDraftId("");
                        setText("");
                        setValidation(undefined);
                      }}
                    >
                      All scenarios
                    </Button>
                    <Button
                      size="small"
                      startIcon={<CheckCircleOutlineIcon />}
                      variant="outlined"
                      disabled={!draftId}
                      onClick={() =>
                        execute(async () => {
                          const draft = await api<Draft>(
                            `/api/scenario-drafts/${encodeURIComponent(draftId)}`,
                          );
                          apply(
                            draft,
                            draft.validation.isValid
                              ? "Draft is valid."
                              : "Draft has validation issues.",
                          );
                        })
                      }
                    >
                      Validate
                    </Button>
                    <Button
                      size="small"
                      startIcon={<PreviewOutlinedIcon />}
                      variant="outlined"
                      disabled={!draftId}
                      onClick={() =>
                        execute(async () => {
                          const result = await api<{
                            isValid: boolean;
                            validation: Validation;
                            preview?: { startState: State };
                          }>(
                            `/api/scenario-drafts/${encodeURIComponent(draftId)}/preview`,
                            { method: "POST" },
                          );
                          setValidation(result.validation);
                          if (result.preview)
                            setSelectedId(result.preview.startState.id);
                          setMessage(
                            result.preview
                              ? "Start-state preview loaded."
                              : "Preview is unavailable until valid.",
                          );
                        })
                      }
                    >
                      Preview
                    </Button>
                    <Button
                      size="small"
                      startIcon={<SaveOutlinedIcon />}
                      variant="contained"
                      onClick={() => execute(save)}
                      disabled={!definition || !draftId}
                    >
                      Save draft
                    </Button>
                    <Button
                      size="small"
                      startIcon={<PublishOutlinedIcon />}
                      variant="contained"
                      color="secondary"
                      disabled={!draftId}
                      onClick={() =>
                        execute(async () => {
                          const result = await api<{
                            scenarioId?: string;
                            version?: string;
                          }>(
                            `/api/scenario-drafts/${encodeURIComponent(draftId)}/publish`,
                            { method: "POST" },
                          );
                          setMessage(
                            `Published ${result.scenarioId} version ${result.version}.`,
                          );
                          await list();
                        })
                      }
                    >
                      Publish
                    </Button>
                  </Stack>
                </Stack>
              </CardContent>
            </Card>
            {validationIssues}
          </Stack>
        </Grid>
        <Grid size={{ xs: 12 }}>
          <Stack spacing={2.5}>
            <Tabs
              value={workspaceTab}
              onChange={(_, value) => setWorkspaceTab(value)}
              aria-label="Designer workspace tabs"
            >
              <Tab label="Scenario setup" />
              <Tab label="Visual designer" />
            </Tabs>
            {workspaceTab === 0 ? (
              <Card>
                <CardContent>
                  <Typography variant="overline" color="primary.main">
                    Scenario setup
                  </Typography>
                  {definition ? (
                    <Grid container spacing={2}>
                      <Grid size={{ xs: 12, lg: 5 }}>
                        <Card variant="outlined" sx={{ height: "100%" }}>
                          <CardContent>
                            <Typography variant="h6" gutterBottom>
                              Scenario metadata
                            </Typography>
                          <Stack spacing={1.25}>
                            <TextField
                              size="small"
                              label="Scenario name"
                              value={definition.scenario?.name || ""}
                              onChange={(event) =>
                                meta("name", event.target.value)
                              }
                            />
                            <TextField
                              size="small"
                              label="Scenario ID"
                              value={definition.scenario?.id || ""}
                              helperText="A stable published scenario ID."
                              onChange={(event) =>
                                meta("id", event.target.value)
                              }
                            />
                            <TextField
                              size="small"
                              label="Version"
                              value={definition.scenario?.version || ""}
                              helperText="Increase for every new release."
                              onChange={(event) =>
                                meta("version", event.target.value)
                              }
                            />
                            <TextField
                              size="small"
                              label="Description"
                              multiline
                              minRows={4}
                              value={definition.scenario?.description || ""}
                              onChange={(event) =>
                                meta("description", event.target.value)
                              }
                            />
                          </Stack>
                          </CardContent>
                        </Card>
                      </Grid>
                      <Grid size={{ xs: 12, lg: 7 }}>
                        <Card variant="outlined" sx={{ height: "100%" }}>
                          <CardContent>
                            <Stack spacing={2}>
                              <Stack
                        direction={{ xs: "column", sm: "row" }}
                        justifyContent="space-between"
                        alignItems={{ xs: "stretch", sm: "center" }}
                        spacing={1}
                      >
                        <Box>
                          <Typography variant="h6">
                            Scenario measures
                          </Typography>
                          <Typography variant="body2" color="text.secondary">
                            Reusable measures can be assigned to individual
                            states in the Visual designer.
                          </Typography>
                        </Box>
                        <Button
                          startIcon={<AddOutlinedIcon />}
                          variant="outlined"
                          onClick={addMeasure}
                        >
                          Add measure
                        </Button>
                              </Stack>
                      <TableContainer
                        sx={{
                          border: 1,
                          borderColor: "divider",
                          borderRadius: 1,
                        }}
                      >
                        <Table size="small" aria-label="Scenario measures">
                          <TableHead>
                            <TableRow>
                              <TableCell>ID</TableCell>
                              <TableCell>Name</TableCell>
                              <TableCell>Description</TableCell>
                              <TableCell align="right">Actions</TableCell>
                            </TableRow>
                          </TableHead>
                          <TableBody>
                            {measures.map((measure) => (
                              <TableRow
                                hover
                                key={measure.id}
                                selected={measure.id === selectedMeasureId}
                                onClick={() => setSelectedMeasureId(measure.id)}
                                sx={{ cursor: "pointer" }}
                              >
                                <TableCell>{measure.id}</TableCell>
                                <TableCell>{measure.name}</TableCell>
                                <TableCell>{measure.description}</TableCell>
                                <TableCell align="right">
                                  <Button
                                    size="small"
                                    color="error"
                                    onClick={(event) => {
                                      event.stopPropagation();
                                      setMeasureToDelete(measure);
                                    }}
                                  >
                                    Remove
                                  </Button>
                                </TableCell>
                              </TableRow>
                            ))}
                            {!measures.length && (
                              <TableRow>
                                <TableCell colSpan={4} align="center">
                                  No measures added yet.
                                </TableCell>
                              </TableRow>
                            )}
                          </TableBody>
                        </Table>
                      </TableContainer>
                      {selectedMeasure && (
                        <Card variant="outlined">
                          <CardContent>
                            <Stack spacing={1.25}>
                              <Typography variant="subtitle2">
                                Edit selected measure · {selectedMeasure.id}
                              </Typography>
                              <TextField
                                size="small"
                                label="Measure name"
                                value={selectedMeasure.name || ""}
                                onChange={(event) =>
                                  updateMeasure(
                                    selectedMeasure.id || "",
                                    "name",
                                    event.target.value,
                                  )
                                }
                              />
                              <TextField
                                size="small"
                                label="Description"
                                multiline
                                minRows={3}
                                value={selectedMeasure.description || ""}
                                onChange={(event) =>
                                  updateMeasure(
                                    selectedMeasure.id || "",
                                    "description",
                                    event.target.value,
                                  )
                                }
                              />
                            </Stack>
                          </CardContent>
                        </Card>
                      )}
                            </Stack>
                          </CardContent>
                        </Card>
                      </Grid>
                    </Grid>
                  ) : (
                    <Typography color="text.secondary">
                      Select or create a draft to configure the scenario.
                    </Typography>
                  )}
                </CardContent>
              </Card>
            ) : (
              <>
                <Card>
                  <CardContent>
                    <Stack
                      direction={{ xs: "column", md: "row" }}
                      justifyContent="space-between"
                      spacing={1.5}
                      sx={{ mb: 2 }}
                    >
                      <Box>
                        <Typography variant="overline" color="primary.main">
                          Visual workflow
                        </Typography>
                        <Typography variant="h6">Scenario canvas</Typography>
                        <Typography variant="body2" color="text.secondary">
                          Arrange states visually, then configure the selected
                          state.
                        </Typography>
                      </Box>
                      <Stack direction="row" spacing={1} alignItems="center">
                        <Chip
                          label={
                            states.length
                              ? `${states.length} states`
                              : "No states loaded"
                          }
                        />
                        <Button
                          startIcon={<AutoFixHighOutlinedIcon />}
                          variant="outlined"
                          onClick={() => {
                            update((d) => ({
                              ...d,
                              editor: {
                                ...d.editor,
                                positions: autoLayout(states),
                              },
                            }));
                            setMessage(
                              "Applied automatic layout. Save the draft to retain it.",
                            );
                          }}
                          disabled={!states.length}
                        >
                          Layout
                        </Button>
                        <Button
                          startIcon={<AddOutlinedIcon />}
                          variant="contained"
                          color="secondary"
                          onClick={addState}
                          disabled={!definition}
                        >
                          Add state
                        </Button>
                      </Stack>
                    </Stack>
                    <Grid container spacing={2}>
                      <Grid size={{ xs: 12, xl: 9 }}>
                        <ScenarioFlowCanvas
                          states={states}
                          transitions={transitions}
                          positions={positions}
                          selectedId={selectedId}
                          onSelect={setSelectedId}
                          onPositionsChange={(p) =>
                            update((d) => ({
                              ...d,
                              editor: { ...d.editor, positions: p },
                            }))
                          }
                        />
                        <Grid container spacing={2.5}>
                          <Grid size={{ xs: 12 }}>
                            <Accordion
                              expanded={advanced}
                              onChange={(_, x) => setAdvanced(x)}
                            >
                              <AccordionSummary expandIcon={<ExpandMoreIcon />}>
                                <Box>
                                  <Typography
                                    variant="overline"
                                    color="primary.main"
                                  >
                                    Advanced mode
                                  </Typography>
                                  <Typography variant="h6">
                                    Advanced JSON
                                  </Typography>
                                </Box>
                              </AccordionSummary>
                              <AccordionDetails>
                                {definition ? (
                                  <Stack spacing={1.5}>
                                    <Typography
                                      variant="body2"
                                      color="text.secondary"
                                    >
                                      Inspect the definition as an expandable
                                      tree. Use raw editing only for specialised
                                      rules.
                                    </Typography>
                                    <Box
                                      sx={{
                                        maxHeight: 330,
                                        overflow: "auto",
                                        p: 1.25,
                                        bgcolor: "grey.50",
                                        borderRadius: 1,
                                      }}
                                    >
                                      {raw ? (
                                        <Stack spacing={1}>
                                          <TextField
                                            aria-label="Scenario JSON definition"
                                            multiline
                                            minRows={18}
                                            fullWidth
                                            value={text}
                                            onChange={(e) =>
                                              setText(e.target.value)
                                            }
                                            onKeyDown={(event) =>
                                              event.stopPropagation()
                                            }
                                            slotProps={{
                                              input: {
                                                sx: {
                                                  fontFamily:
                                                    "ui-monospace,monospace",
                                                  fontSize: 12,
                                                },
                                              },
                                            }}
                                          />
                                          {rawJsonInvalid && (
                                            <Alert severity="warning">
                                              JSON is incomplete or invalid. You can
                                              keep editing; it will not be saved until
                                              the JSON is valid.
                                            </Alert>
                                          )}
                                        </Stack>
                                      ) : (
                                        <Tree value={definition} />
                                      )}
                                    </Box>
                                    <Button
                                      size="small"
                                      variant="outlined"
                                      onClick={() => setRaw(!raw)}
                                    >
                                      {raw ? "Show JSON tree" : "Edit raw JSON"}
                                    </Button>
                                  </Stack>
                                ) : (
                                  <Typography color="text.secondary">
                                    Select a draft to inspect its definition.
                                  </Typography>
                                )}
                              </AccordionDetails>
                            </Accordion>
                          </Grid>
                        </Grid>
                      </Grid>
                      <Grid size={{ xs: 12, xl: 3 }}>
                        <Card
                          variant="outlined"
                          sx={{
                            "& .MuiInputBase-input, & .MuiSelect-select": {
                              fontSize: "0.8125rem",
                            },
                            "& .MuiInputLabel-root": {
                              fontSize: "0.8125rem",
                            },
                            "& .MuiFormHelperText-root": {
                              fontSize: "0.6875rem",
                            },
                          }}
                        >
                          <CardContent>
                            <Typography variant="overline" color="primary.main">
                              State editor
                            </Typography>
                            <Typography
                              variant="subtitle1"
                              gutterBottom
                              sx={{ fontSize: "0.9375rem", fontWeight: 600 }}
                            >
                              {selected?.name ||
                                selected?.id ||
                                "Select a state"}
                            </Typography>
                            {selected ? (
                              <Stack spacing={1.25}>
                                <Tabs
                                  value={stateEditorTab}
                                  onChange={(_, value) =>
                                    setStateEditorTab(value)
                                  }
                                  variant="fullWidth"
                                  aria-label="State editor tabs"
                                >
                                  <Tab label="Options" />
                                  <Tab label="Assessment" />
                                  <Tab label="AI persona" />
                                </Tabs>
                                {stateEditorTab === 0 && (
                                  <Stack spacing={1.25}>
                                    <TextField
                                      size="small"
                                      label="State ID"
                                      value={selected.id || ""}
                                      onBlur={(e) => {
                                        const id = e.target.value.trim();
                                        if (
                                          id &&
                                          id !== selectedId &&
                                          !states.some((x) => x.id === id)
                                        ) {
                                          update((d) => ({
                                            ...d,
                                            scenario: {
                                              ...d.scenario,
                                              startStateId:
                                                d.scenario?.startStateId ===
                                                selectedId
                                                  ? id
                                                  : d.scenario?.startStateId,
                                            },
                                            states: (d.states ?? []).map((x) =>
                                              x.id === selectedId
                                                ? { ...x, id }
                                                : x,
                                            ),
                                            transitions: (
                                              d.transitions ?? []
                                            ).map((x) => ({
                                              ...x,
                                              fromStateId:
                                                x.fromStateId === selectedId
                                                  ? id
                                                  : x.fromStateId,
                                              toStateId:
                                                x.toStateId === selectedId
                                                  ? id
                                                  : x.toStateId,
                                            })),
                                          }));
                                          setSelectedId(id);
                                        }
                                      }}
                                    />
                                    <TextField
                                      size="small"
                                      label="Name"
                                      value={selected.name || ""}
                                      onChange={(e) =>
                                        update((d) => ({
                                          ...d,
                                          states: (d.states ?? []).map((x) =>
                                            x.id === selectedId
                                              ? { ...x, name: e.target.value }
                                              : x,
                                          ),
                                        }))
                                      }
                                    />
                                    <TextField
                                      size="small"
                                      label="Learning objective"
                                      value={selected.objective || ""}
                                      multiline
                                      minRows={2}
                                      onChange={(e) =>
                                        update((d) => ({
                                          ...d,
                                          states: (d.states ?? []).map((x) =>
                                            x.id === selectedId
                                              ? {
                                                  ...x,
                                                  objective: e.target.value,
                                                }
                                              : x,
                                          ),
                                        }))
                                      }
                                    />
                                    <TextField
                                      size="small"
                                      label="Trainee prompt"
                                      value={selected.interaction?.prompt || ""}
                                      multiline
                                      minRows={2}
                                      onChange={(e) =>
                                        update((d) => ({
                                          ...d,
                                          states: (d.states ?? []).map((x) =>
                                            x.id === selectedId
                                              ? {
                                                  ...x,
                                                  interaction: {
                                                    ...x.interaction,
                                                    mode:
                                                      x.interaction?.mode ||
                                                      "free_text",
                                                    prompt: e.target.value,
                                                  },
                                                }
                                              : x,
                                          ),
                                        }))
                                      }
                                    />
                                    <Divider />
                                    <Typography variant="subtitle2">
                                      Retry policy
                                    </Typography>
                                    <Typography
                                      variant="body2"
                                      color="text.secondary"
                                    >
                                      Configure how many attempts are allowed
                                      and how the AI should vary its wording
                                      when the trainee retries.
                                    </Typography>
                                    <TextField
                                      size="small"
                                      label="Maximum attempts"
                                      type="number"
                                      value={
                                        selected.retryPolicy?.maxAttempts ?? ""
                                      }
                                      slotProps={{
                                        htmlInput: { min: 1, max: 20 },
                                      }}
                                      onChange={(event) =>
                                        update((d) => ({
                                          ...d,
                                          states: (d.states ?? []).map(
                                            (state) =>
                                              state.id === selectedId
                                                ? {
                                                    ...state,
                                                    retryPolicy: {
                                                      ...state.retryPolicy,
                                                      maxAttempts: event.target
                                                        .value
                                                        ? Number(
                                                            event.target.value,
                                                          )
                                                        : undefined,
                                                    },
                                                  }
                                                : state,
                                          ),
                                        }))
                                      }
                                      onBlur={(event) => {
                                        const value = Math.max(
                                          1,
                                          Math.min(
                                            20,
                                            Number(event.target.value) || 1,
                                          ),
                                        );
                                        update((d) => ({
                                          ...d,
                                          states: (d.states ?? []).map(
                                            (state) =>
                                              state.id === selectedId
                                                ? {
                                                    ...state,
                                                    retryPolicy: {
                                                      ...state.retryPolicy,
                                                      maxAttempts: value,
                                                    },
                                                  }
                                                : state,
                                          ),
                                        }));
                                      }}
                                    />
                                    <TextField
                                      size="small"
                                      label="Variation instruction"
                                      placeholder="For example: Rephrase the customer's concern without changing the learning objective."
                                      multiline
                                      minRows={3}
                                      helperText="Used by the AI to generate a different wording on each retry."
                                      value={
                                        selected.retryPolicy
                                          ?.variationInstruction || ""
                                      }
                                      onChange={(event) =>
                                        update((d) => ({
                                          ...d,
                                          states: (d.states ?? []).map(
                                            (state) =>
                                              state.id === selectedId
                                                ? {
                                                    ...state,
                                                    retryPolicy: {
                                                      ...state.retryPolicy,
                                                      variationInstruction:
                                                        event.target.value,
                                                    },
                                                  }
                                                : state,
                                          ),
                                        }))
                                      }
                                    />
                                  </Stack>
                                )}
                                {stateEditorTab === 1 && (
                                  <Stack spacing={1.25}>
                                    <Typography variant="subtitle2">
                                      State assessment
                                    </Typography>
                                    <Typography
                                      variant="body2"
                                      color="text.secondary"
                                    >
                                      Assign reusable scenario measures and set
                                      evidence for this state. Assigned weights
                                      must total 100.
                                    </Typography>
                                    <Typography
                                      variant="body2"
                                      fontWeight={600}
                                    >
                                      Assigned measures:{" "}
                                      {selectedAssignments.length} · Total
                                      weight: {selectedWeightTotal}%
                                    </Typography>
                                    <FormControl size="small" fullWidth>
                                      <InputLabel id="selected-state-measure-label">
                                        Selected assessment measure
                                      </InputLabel>
                                      <Select
                                        labelId="selected-state-measure-label"
                                        label="Selected assessment measure"
                                        value={selectedAssessmentMeasureId || ""}
                                        MenuProps={{
                                          slotProps: {
                                            paper: {
                                              sx: {
                                                "& .MuiMenuItem-root": {
                                                  fontSize: "0.8125rem",
                                                },
                                              },
                                            },
                                          },
                                        }}
                                        onChange={(event) =>
                                          setSelectedAssessmentMeasureId(event.target.value)
                                        }
                                      >
                                        {selectedAssignments.map((assignment) => {
                                          const measure = definition?.measurements?.find(
                                            (item) => item.id === assignment.measurementId,
                                          );
                                          return (
                                            <MenuItem
                                              key={assignment.measurementId}
                                              value={assignment.measurementId}
                                            >
                                              {`${measure?.name || assignment.measurementId} (${assignment.weight ?? 0}%)`}
                                            </MenuItem>
                                          );
                                        })}
                                      </Select>
                                    </FormControl>
                                    <FormControl size="small" fullWidth>
                                      <InputLabel id="state-measure-label">
                                        Add a scenario measure
                                      </InputLabel>
                                      <Select
                                        labelId="state-measure-label"
                                        label="Add a scenario measure"
                                        value=""
                                        MenuProps={{
                                          slotProps: {
                                            paper: {
                                              sx: {
                                                "& .MuiMenuItem-root": {
                                                  fontSize: "0.8125rem",
                                                },
                                              },
                                            },
                                          },
                                        }}
                                        onChange={(event) => {
                                          if (event.target.value) {
                                            addStateAssessment(
                                              event.target.value,
                                            );
                                            setSelectedAssessmentMeasureId(
                                              event.target.value,
                                            );
                                          }
                                        }}
                                      >
                                        {(definition?.measurements ?? []).map(
                                          (measure) => (
                                            <MenuItem
                                              key={measure.id}
                                              value={measure.id}
                                              disabled={selectedAssignments.some(
                                                (assignment) =>
                                                  assignment.measurementId ===
                                                  measure.id,
                                              )}
                                            >
                                              {selectedAssignments.some(
                                                (assignment) =>
                                                  assignment.measurementId ===
                                                  measure.id,
                                              )
                                                ? `${measure.name || measure.id} — selected (${selectedAssignments.find((assignment) => assignment.measurementId === measure.id)?.weight ?? 0}%)`
                                                : `${measure.name || measure.id} · ${measure.id}`}
                                            </MenuItem>
                                          ),
                                        )}
                                      </Select>
                                    </FormControl>
                                    {selectedAssessment && (() => {
                                      const assignment = selectedAssessment;
                                      const measure = definition?.measurements?.find(
                                        (item) => item.id === assignment.measurementId,
                                      );
                                      return (
                                        <Stack spacing={1}>
                                          <Typography variant="subtitle2">
                                            {measure?.name || assignment.measurementId}
                                          </Typography>
                                          <TextField
                                            size="small"
                                            label="Weight (%)"
                                            type="number"
                                            slotProps={{ htmlInput: { min: 0, max: 100 } }}
                                            value={assignment.weight ?? 0}
                                            onChange={(event) =>
                                              updateStateAssessment(
                                                assignment.measurementId || "",
                                                {
                                                  weight: Math.max(
                                                    0,
                                                    Math.min(100, Number(event.target.value) || 0),
                                                  ),
                                                },
                                              )
                                            }
                                          />
                                          <TextField
                                            size="small"
                                            label="Criteria / evidence"
                                            multiline
                                            minRows={3}
                                            helperText="Use a new line for each evidence point."
                                            value={(assignment.criteria ?? []).join("\n")}
                                            onChange={(event) =>
                                              updateStateAssessment(
                                                assignment.measurementId || "",
                                                {
                                                  criteria: event.target.value
                                                    .split("\n")
                                                    .map((item) => item.trim())
                                                    .filter(Boolean),
                                                },
                                              )
                                            }
                                          />
                                          <Button
                                            size="small"
                                            color="error"
                                            sx={{ alignSelf: "start" }}
                                            onClick={() => {
                                              removeStateAssessment(assignment.measurementId || "");
                                              setSelectedAssessmentMeasureId(
                                                selectedAssignments.find(
                                                  (item) => item.measurementId !== assignment.measurementId,
                                                )?.measurementId,
                                              );
                                            }}
                                          >
                                            Remove assessment
                                          </Button>
                                        </Stack>
                                      );
                                    })()}
                                    <Divider sx={{ mt: 0.5 }} />
                                    <Stack spacing={1}>
                                      <Stack
                                        direction="row"
                                        justifyContent="space-between"
                                        alignItems="center"
                                      >
                                        <Box>
                                          <Typography variant="subtitle2">
                                            Critical rules
                                          </Typography>
                                          <Typography variant="body2" color="text.secondary">
                                            A critical-rule failure retries this state and requires trainer review after the maximum attempts.
                                          </Typography>
                                        </Box>
                                        <Button
                                          size="small"
                                          onClick={() =>
                                            setSelectedCriticalRuleId(addCriticalRule())
                                          }
                                        >
                                          Add critical rule
                                        </Button>
                                      </Stack>
                                      <FormControl size="small" fullWidth>
                                        <InputLabel id="selected-critical-rule-label">
                                          Selected critical rule
                                        </InputLabel>
                                        <Select
                                          labelId="selected-critical-rule-label"
                                          label="Selected critical rule"
                                          value={selectedCriticalRuleId || ""}
                                          onChange={(event) =>
                                            setSelectedCriticalRuleId(event.target.value)
                                          }
                                        >
                                          {selectedCriticalRules.map((rule) => (
                                            <MenuItem key={rule.id} value={rule.id}>
                                              {rule.id || "Unnamed critical rule"}
                                            </MenuItem>
                                          ))}
                                        </Select>
                                      </FormControl>
                                      {selectedCriticalRule && (
                                        <Stack spacing={1}>
                                          <TextField
                                            size="small"
                                            label="Rule ID"
                                            value={selectedCriticalRule.id || ""}
                                            onChange={(event) => {
                                              const nextId = event.target.value;
                                              updateCriticalRule(
                                                selectedCriticalRule.id || "",
                                                { id: nextId },
                                              );
                                              setSelectedCriticalRuleId(nextId);
                                            }}
                                          />
                                          <TextField
                                            size="small"
                                            label="Prohibited behaviour"
                                            multiline
                                            minRows={2}
                                            value={selectedCriticalRule.description || ""}
                                            onChange={(event) =>
                                              updateCriticalRule(selectedCriticalRule.id || "", {
                                                description: event.target.value,
                                              })
                                            }
                                          />
                                          <Chip
                                            size="small"
                                            label="Retry, then needs review after maximum attempts"
                                            color="warning"
                                            sx={{ alignSelf: "start" }}
                                          />
                                          <Button
                                            size="small"
                                            color="error"
                                            sx={{ alignSelf: "start" }}
                                            onClick={() => {
                                              removeCriticalRule(selectedCriticalRule.id || "");
                                              setSelectedCriticalRuleId(
                                                selectedCriticalRules.find(
                                                  (rule) => rule.id !== selectedCriticalRule.id,
                                                )?.id,
                                              );
                                            }}
                                          >
                                            Remove critical rule
                                          </Button>
                                        </Stack>
                                      )}
                                      {!selectedCriticalRules.length && (
                                        <Typography variant="body2" color="text.secondary">
                                          No critical rules have been configured for this state.
                                        </Typography>
                                      )}
                                    </Stack>
                                    <Alert
                                      severity={
                                        selected?.type === "interaction" &&
                                        selectedWeightTotal !== 100
                                          ? "error"
                                          : "success"
                                      }
                                    >
                                      Total weight: {selectedWeightTotal}%
                                      {selected?.type === "interaction" &&
                                      selectedWeightTotal !== 100
                                        ? " — adjust assignments to exactly 100% before saving."
                                        : ""}
                                    </Alert>
                                  </Stack>
                                )}
                                {stateEditorTab === 2 && (
                                  <Stack spacing={1.25}>
                                    <Typography variant="subtitle2">
                                      AI persona
                                    </Typography>
                                    <Typography
                                      variant="body2"
                                      color="text.secondary"
                                    >
                                      Define the character the AI should portray
                                      and the context it should use when
                                      generating responses.
                                    </Typography>
                                    <TextField
                                      size="small"
                                      label="Role"
                                      placeholder="For example: Frustrated customer"
                                      value={selected.aiPersona?.role || ""}
                                      onChange={(event) =>
                                        update((d) => ({
                                          ...d,
                                          states: (d.states ?? []).map(
                                            (state) =>
                                              state.id === selectedId
                                                ? {
                                                    ...state,
                                                    aiPersona: {
                                                      ...state.aiPersona,
                                                      role: event.target.value,
                                                    },
                                                  }
                                                : state,
                                          ),
                                        }))
                                      }
                                    />
                                    <TextField
                                      size="small"
                                      label="Emotion"
                                      placeholder="For example: Concerned but impatient"
                                      value={selected.aiPersona?.emotion || ""}
                                      onChange={(event) =>
                                        update((d) => ({
                                          ...d,
                                          states: (d.states ?? []).map(
                                            (state) =>
                                              state.id === selectedId
                                                ? {
                                                    ...state,
                                                    aiPersona: {
                                                      ...state.aiPersona,
                                                      emotion:
                                                        event.target.value,
                                                    },
                                                  }
                                                : state,
                                          ),
                                        }))
                                      }
                                    />
                                    <TextField
                                      size="small"
                                      label="Context"
                                      placeholder="Describe the situation, relevant history, and wording the persona should use."
                                      multiline
                                      minRows={5}
                                      value={selected.aiPersona?.context || ""}
                                      onChange={(event) =>
                                        update((d) => ({
                                          ...d,
                                          states: (d.states ?? []).map(
                                            (state) =>
                                              state.id === selectedId
                                                ? {
                                                    ...state,
                                                    aiPersona: {
                                                      ...state.aiPersona,
                                                      context:
                                                        event.target.value,
                                                    },
                                                  }
                                                : state,
                                          ),
                                        }))
                                      }
                                    />
                                  </Stack>
                                )}
                                {stateEditorTab === 0 && (
                                  <Stack spacing={1.25}>
                                    <Typography variant="subtitle2">
                                      Outgoing transitions
                                    </Typography>
                                    {transitions
                                      .filter(
                                        (x) => x.fromStateId === selected.id,
                                      )
                                      .map((x) => (
                                        <Chip
                                          key={x.id}
                                          size="small"
                                          label={`${x.toStateId} (${x.condition?.type || "condition"}${x.condition?.minimumScore !== undefined ? ` >= ${x.condition.minimumScore}` : ""})`}
                                        />
                                      ))}
                                    <Button
                                      color="error"
                                      variant="outlined"
                                      onClick={deleteSelectedState}
                                    >
                                      Delete selected state
                                    </Button>
                                  </Stack>
                                )}
                              </Stack>
                            ) : (
                              <Typography
                                variant="body2"
                                color="text.secondary"
                              >
                                Select a state on the canvas to edit it, or
                                click Add state to create the first training
                                step.
                              </Typography>
                            )}
                          </CardContent>
                        </Card>
                      </Grid>
                    </Grid>
                  </CardContent>
                </Card>
              </>
            )}
            {error && <Alert severity="error">{error}</Alert>}
          </Stack>
        </Grid>
      </Grid>
      <Dialog
        open={Boolean(measureToDelete)}
        onClose={() => setMeasureToDelete(undefined)}
        maxWidth="xs"
        fullWidth
      >
        <DialogTitle>Remove scenario measure?</DialogTitle>
        <DialogContent>
          <Typography>
            Are you sure you want to delete “
            {measureToDelete?.name || measureToDelete?.id}”? It will also be
            removed from every state assessment that uses it.
          </Typography>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setMeasureToDelete(undefined)}>Cancel</Button>
          <Button
            color="error"
            variant="contained"
            onClick={() => {
              if (measureToDelete?.id) removeMeasure(measureToDelete.id);
              setMeasureToDelete(undefined);
            }}
          >
            Delete measure
          </Button>
        </DialogActions>
      </Dialog>
      <Dialog
        open={newOpen}
        onClose={() => setNewOpen(false)}
        maxWidth="xs"
        fullWidth
      >
        <DialogTitle>New scenario draft</DialogTitle>
        <DialogContent>
          <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
            Set up the scenario before creating it. A blank scenario is ready
            for you to add the first state; the template copies the existing
            flow.
          </Typography>
          {error && (
            <Alert severity="error" sx={{ mb: 2 }}>
              {error}
            </Alert>
          )}
          <TextField
            autoFocus
            fullWidth
            label="Draft ID"
            value={newId}
            onChange={(e) => setNewId(e.target.value)}
            helperText="Letters, numbers, underscores and hyphens only."
          />
          <TextField
            fullWidth
            sx={{ mt: 2 }}
            label="Scenario name"
            value={newName}
            onChange={(e) => setNewName(e.target.value)}
          />
          <TextField
            fullWidth
            sx={{ mt: 2 }}
            label="Version"
            value={newVersion}
            onChange={(e) => setNewVersion(e.target.value)}
          />
          <TextField
            fullWidth
            sx={{ mt: 2 }}
            label="Description"
            multiline
            minRows={2}
            value={newDescription}
            onChange={(e) => setNewDescription(e.target.value)}
          />
          <FormControl sx={{ mt: 2 }}>
            <Typography variant="subtitle2">Starting pattern</Typography>
            <RadioGroup
              value={newPattern}
              onChange={(e) => setNewPattern(e.target.value)}
            >
              <FormControlLabel
                value="blank"
                control={<Radio />}
                label="Blank scenario - add the first state yourself"
              />
              <FormControlLabel
                value="template"
                control={<Radio />}
                label="Use Angry Customer template"
              />
            </RadioGroup>
          </FormControl>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setNewOpen(false)}>Cancel</Button>
          <Button variant="contained" onClick={() => execute(create)}>
            Create draft
          </Button>
        </DialogActions>
      </Dialog>
    </>
  );
}
