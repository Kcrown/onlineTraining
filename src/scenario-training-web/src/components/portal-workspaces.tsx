"use client";

import { FormEvent, useCallback, useEffect, useRef, useState } from "react";
import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  Checkbox,
  Chip,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Divider,
  FormControl,
  FormControlLabel,
  FormGroup,
  InputLabel,
  LinearProgress,
  MenuItem,
  Select,
  Radio,
  RadioGroup,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TablePagination,
  TableRow,
  Tab,
  Tabs,
  TextField,
  Typography,
  Stack as MuiStack,
  type StackProps,
} from "@mui/material";
import PlayArrowIcon from "@mui/icons-material/PlayArrow";
import RefreshIcon from "@mui/icons-material/Refresh";
import SaveIcon from "@mui/icons-material/Save";
import MicIcon from "@mui/icons-material/Mic";
import StopIcon from "@mui/icons-material/Stop";
import AddOutlinedIcon from "@mui/icons-material/AddOutlined";
import { getIdentity, Identity } from "@/lib/auth";
import { useToast } from "@/components/providers";

function Stack({
  justifyContent,
  alignItems,
  sx,
  ...props
}: StackProps & { justifyContent?: unknown; alignItems?: unknown }) {
  return (
    <MuiStack
      {...props}
      sx={{ justifyContent, alignItems, ...(sx as object) } as StackProps["sx"]}
    />
  );
}

type Session = {
  sessionId: string;
  traineeId: string;
  currentStateId: string;
  attempt: number;
  status: string;
  latestScore: number | null;
  feedback: string | null;
  customerMessage: string | null;
  interactions: Interaction[];
  latestAssessment?: Assessment | null;
  trainerReview?: TrainerReview | null;
  trainerReviewerDisplayName?: string | null;
  completedReport?: CompletedReport | null;
  learningGaps?: LearningGap[];
  startedAtUtc?: string | null;
  completedAtUtc?: string | null;
  lastActivityAtUtc?: string | null;
  traineeDisplayName?: string | null;
  organizationName?: string | null;
  scenarioId?: string | null;
  scenarioName?: string | null;
  scenarioVersion?: string | null;
};
type Interaction = {
  interactionId: string;
  submittedAtUtc: string;
  stateId: string;
  attempt: number;
  response: string;
  customerMessage?: string | null;
  outcome: string;
  retryReason?: string | null;
  assessment?: Assessment | null;
};
type Assessment = {
  overallScore: number;
  feedback: string;
  evidence: {
    measurementId: string;
    met: boolean;
    scoreOutOfTen?: number;
  }[];
  criticalRuleChecks: { ruleId: string; passed: boolean; message: string }[];
};
type TrainerReview = {
  reviewerId: string;
  decision: string;
  notes?: string | null;
  reviewedAtUtc: string;
};
type LearningGap = {
  stateId: string;
  stateAttempts: number;
  scores: number[];
  unmetEvidence: {
    measurementId: string;
    met: boolean;
    excerpt?: string | null;
  }[];
  assessmentFeedback: string;
  recordedAtUtc: string;
};
type CompletedReport = {
  overallSummary: string;
  performanceSummary: string;
  interactions: {
    interactionId: string;
    summary: string;
    strengths: string[];
    developmentAreas: string[];
    coachingSuggestion: string;
  }[];
  strengths: string[];
  developmentAreas: string[];
  recommendedNextSteps: string[];
  generatedBy: string;
  generatedAtUtc: string;
};
type PublishedScenario = {
  scenarioId: string;
  name: string;
  version: string;
  description?: string | null;
};
type TraineeScenarioAttempt = {
  scenarioId: string;
  scenarioName: string;
  scenarioVersion: string;
  session: Session;
};
type Report = {
  totalSessions: number;
  completionRate: number;
  averageLatestScore: number | null;
  needsReviewSessions: number;
  competencies: { measurementId: string; metRate: number }[];
  scenarios: {
    scenarioName: string;
    sessionCount: number;
    completedCount: number;
    completionRate: number;
    needsReviewCount: number;
    averageLatestScore: number | null;
  }[];
  trainees: {
    traineeId: string;
    sessionCount: number;
    completedCount: number;
    needsReviewCount: number;
    reviewedCount: number;
    averageLatestScore: number | null;
  }[];
};
type AuditEvent = {
  eventId: string;
  occurredAtUtc: string;
  actorUserId: string;
  actorDisplayName?: string;
  action: string;
  resourceType: string;
  resourceId: string;
  outcome: string;
  metadataJson?: string | null;
};
type Member = {
  user: {
    userId: string;
    displayName: string;
    email: string;
    externalSubjectId: string;
    status: string;
  };
  membership: { membershipId: string; roles: string[]; status: string };
  localCredential?: { username: string; passwordChangedAtUtc: string } | null;
};
type OrganizationAiCapabilities = {
  plan: "Basic" | "Pro" | "Enterprise";
  platformOpenAiEnabled: boolean;
  aiScenarioGeneration: boolean;
  aiCustomerSimulation: boolean;
  aiInteractionAssessment: boolean;
  aiCompletedSessionReports: boolean;
  monthlyAiGenerationLimit: number | null;
};
type OrganizationProfile = { organizationId: string; name: string; contactEmail?: string | null; contactPhone?: string | null };
type Roles = "Trainee" | "Trainer" | "Expert" | "Admin";
const roles: Roles[] = ["Trainee", "Trainer", "Expert", "Admin"];

type BrowserSpeechRecognitionEvent = {
  resultIndex: number;
  results: ArrayLike<ArrayLike<{ transcript: string }> & { isFinal?: boolean }>;
};
type BrowserSpeechRecognitionErrorEvent = { error: string };
type BrowserSpeechRecognition = {
  continuous: boolean;
  interimResults: boolean;
  lang: string;
  onresult: ((event: BrowserSpeechRecognitionEvent) => void) | null;
  onerror: ((event: BrowserSpeechRecognitionErrorEvent) => void) | null;
  onend: (() => void) | null;
  start: () => void;
  stop: () => void;
  abort: () => void;
};
type BrowserSpeechRecognitionConstructor = new () => BrowserSpeechRecognition;

function speechRecognitionConstructor():
  | BrowserSpeechRecognitionConstructor
  | undefined {
  if (typeof window === "undefined") return undefined;
  const browserWindow = window as typeof window & {
    SpeechRecognition?: BrowserSpeechRecognitionConstructor;
    webkitSpeechRecognition?: BrowserSpeechRecognitionConstructor;
  };
  return (
    browserWindow.SpeechRecognition ?? browserWindow.webkitSpeechRecognition
  );
}

async function api<T>(path: string, options: RequestInit = {}): Promise<T> {
  const response = await fetch(path, {
    ...options,
    credentials: "include",
    headers: { "Content-Type": "application/json", ...options.headers },
  });
  const body = await response.json().catch(() => ({}));
  if (!response.ok)
    throw new Error(body.message || `Request failed (${response.status}).`);
  return body as T;
}
const label = (value?: string | null) =>
  value ? value.replaceAll("_", " ") : "—";
const score = (value?: number | null) =>
  value == null ? "—" : Number(value).toFixed(1);
const percent = (value?: number | null) => `${Number(value ?? 0).toFixed(1)}%`;
const dateTime = (value?: string | null) =>
  value ? new Date(value).toLocaleString() : "—";
const trainerSessionPresentation = (session: Session): Session =>
  session.traineeDisplayName
    ? {
        ...session,
        traineeId: session.traineeDisplayName ?? "Trainee",
      }
    : session;
const interactionSummary = (interaction: Interaction, index: number) => {
  if (!interaction.assessment)
    return `Interaction ${index + 1} was recorded without an assessment.`;
  const met = interaction.assessment.evidence.filter((item) => item.met).length;
  const total = interaction.assessment.evidence.length;
  const result =
    met === total && total > 0
      ? "met all recorded measures"
      : `met ${met} of ${total} recorded measures`;
  return `Interaction ${index + 1}: the trainee ${result} and received ${interaction.assessment.overallScore}. ${interaction.assessment.feedback}`;
};
const statusColor = (
  status: string,
): "success" | "warning" | "info" | "default" =>
  status === "completed" ||
  status === "completed_with_gaps" ||
  status === "reviewed"
    ? "success"
    : status === "needs_review"
      ? "warning"
      : status === "active"
        ? "info"
        : "default";
const isCompletedSession = (status: string) =>
  status === "completed" || status === "completed_with_gaps";

type MeasureAverage = {
  measurementId: string;
  average: number;
  observations: number;
};

const evidenceScore = (evidence: Assessment["evidence"][number]) =>
  Math.max(
    0,
    Math.min(10, evidence.scoreOutOfTen ?? (evidence.met ? 10 : 0)),
  );

const measureAverages = (interactions: Interaction[]): MeasureAverage[] => {
  const scores = new Map<string, number[]>();

  interactions.forEach((interaction) => {
    interaction.assessment?.evidence.forEach((evidence) => {
      const existing = scores.get(evidence.measurementId) ?? [];
      existing.push(evidenceScore(evidence));
      scores.set(evidence.measurementId, existing);
    });
  });

  return [...scores.entries()]
    .map(([measurementId, values]) => ({
      measurementId,
      average: values.reduce((total, value) => total + value, 0) / values.length,
      observations: values.length,
    }))
    .sort((first, second) => second.average - first.average);
};

function MeasureScoreBars({
  evidence,
  compact = false,
}: {
  evidence: Assessment["evidence"];
  compact?: boolean;
}) {
  if (!evidence.length) return null;

  return (
    <Stack spacing={compact ? 0.75 : 1} sx={{ mt: compact ? 1.25 : 1.5 }}>
      {evidence.map((item) => {
        const value = evidenceScore(item);
        return (
          <Box key={item.measurementId}>
            <Stack
              direction="row"
              justifyContent="space-between"
              alignItems="center"
              spacing={1}
              sx={{ mb: 0.5 }}
            >
              <Typography variant="body2">{item.measurementId}</Typography>
              <Stack direction="row" spacing={0.75} alignItems="center">
                <Typography variant="caption" color="text.secondary">
                  {value.toFixed(1)}/10
                </Typography>
                <Chip
                  size="small"
                  label={item.met ? "Met" : "Not met"}
                  color={item.met ? "success" : "warning"}
                />
              </Stack>
            </Stack>
            <LinearProgress
              variant="determinate"
              value={value * 10}
              color={value >= 8 ? "success" : value >= 7 ? "info" : "warning"}
              sx={{ height: compact ? 6 : 8, borderRadius: 1 }}
            />
          </Box>
        );
      })}
    </Stack>
  );
}

function SessionAssessmentAverages({
  interactions,
}: {
  interactions: Interaction[];
}) {
  const averages = measureAverages(interactions);
  const strengths = averages.filter((item) => item.average >= 8);
  const practice = averages.filter((item) => item.average < 7);

  return (
    <Card variant="outlined">
      <CardContent>
        <Typography variant="subtitle2">Assessment averages</Typography>
        <Typography variant="body2" color="text.secondary" sx={{ mt: 0.5 }}>
          Average evidence score across every assessed interaction.
        </Typography>
        {averages.length ? (
          <>
            <Stack
              direction="row"
              spacing={1}
              sx={{ mt: 1.5, flexWrap: "wrap", rowGap: 1 }}
            >
              <Chip
                size="small"
                color="success"
                label={`${strengths.length} strength${strengths.length === 1 ? "" : "s"}`}
              />
              <Chip
                size="small"
                color={practice.length ? "warning" : "default"}
                label={`${practice.length} practice focus${practice.length === 1 ? "" : "es"}`}
              />
            </Stack>
            <Stack spacing={1.25} sx={{ mt: 1.5 }}>
              {averages.map((item) => (
                <Box key={item.measurementId}>
                  <Stack
                    direction="row"
                    justifyContent="space-between"
                    spacing={1}
                    sx={{ mb: 0.5 }}
                  >
                    <Typography variant="body2">{item.measurementId}</Typography>
                    <Typography variant="caption" color="text.secondary">
                      {item.average.toFixed(1)}/10 · {item.observations} interaction
                      {item.observations === 1 ? "" : "s"}
                    </Typography>
                  </Stack>
                  <LinearProgress
                    variant="determinate"
                    value={item.average * 10}
                    color={
                      item.average >= 8
                        ? "success"
                        : item.average >= 7
                          ? "info"
                          : "warning"
                    }
                    sx={{ height: 8, borderRadius: 1 }}
                  />
                </Box>
              ))}
            </Stack>
          </>
        ) : (
          <Typography variant="body2" color="text.secondary" sx={{ mt: 1 }}>
            No scored measure evidence is available yet.
          </Typography>
        )}
      </CardContent>
    </Card>
  );
}
function ErrorAlert({ error }: { error?: string }) {
  const { showToast } = useToast();
  useEffect(() => {
    if (error) showToast(error, "error");
  }, [error, showToast]);
  return error ? <Alert severity="error">{error}</Alert> : null;
}
function EmptyRow({ colSpan, text }: { colSpan: number; text: string }) {
  return (
    <TableRow>
      <TableCell
        colSpan={colSpan}
        align="center"
        sx={{ py: 4, color: "text.secondary" }}
      >
        {text}
      </TableCell>
    </TableRow>
  );
}
function Metric({
  label: metricLabel,
  value,
  attention,
}: {
  label: string;
  value: string | number;
  attention?: boolean;
}) {
  return (
    <Card
      variant="outlined"
      sx={attention ? { borderColor: "warning.main" } : undefined}
    >
      <CardContent>
        <Typography variant="body2" color="text.secondary">
          {metricLabel}
        </Typography>
        <Typography variant="h4" color={attention ? "warning.dark" : undefined}>
          {value}
        </Typography>
      </CardContent>
    </Card>
  );
}

export function TraineeWorkspace() {
  const { showToast } = useToast();
  const [identity, setIdentity] = useState<Identity>();
  const [scenarioId, setScenarioId] = useState("CS_ANGRY_CUSTOMER_001");
  const [version, setVersion] = useState("0.1.0");
  const [publishedScenarios, setPublishedScenarios] = useState<
    PublishedScenario[]
  >([]);
  const [attempts, setAttempts] = useState<TraineeScenarioAttempt[]>([]);
  const [selectedAttemptId, setSelectedAttemptId] = useState<string>();
  const [scenarioPage, setScenarioPage] = useState(0);
  const [session, setSession] = useState<Session>();
  const [responseText, setResponseText] = useState("");
  const [error, setError] = useState<string>();
  const [busy, setBusy] = useState(false);
  const [speechSupported, setSpeechSupported] = useState(false);
  const [listening, setListening] = useState(false);
  const [speechLanguage, setSpeechLanguage] = useState("browser");
  const recognitionRef = useRef<BrowserSpeechRecognition | undefined>(
    undefined,
  );
  useEffect(() => {
    getIdentity().then((value) => value && setIdentity(value));
    setSpeechSupported(Boolean(speechRecognitionConstructor()));
    return () => recognitionRef.current?.abort();
  }, []);
  const refreshAttempts = useCallback(async () => {
    try {
      setAttempts(
        await api<TraineeScenarioAttempt[]>("/api/training-sessions/mine"),
      );
    } catch (cause) {
      setError(
        cause instanceof Error
          ? cause.message
          : "Unable to load your scenario history.",
      );
    }
  }, []);
  useEffect(() => {
    refreshAttempts();
  }, [refreshAttempts]);
  const latestAttemptFor = (publishedScenario: PublishedScenario) =>
    attempts.find(
      (attempt) =>
        attempt.scenarioId === publishedScenario.scenarioId &&
        attempt.scenarioVersion === publishedScenario.version,
    );
  const selectedAttempt = selectedAttemptId
    ? attempts.find(
        (attempt) => attempt.session.sessionId === selectedAttemptId,
      )
    : attempts.find(
        (attempt) =>
          attempt.scenarioId === scenarioId &&
          attempt.scenarioVersion === version,
      );
  const isSelectedScenarioLocked = attempts.some(
    (attempt) => attempt.scenarioId === scenarioId,
  );
  const scenariosPerPage = 8;
  const scenarioRows = [
    ...attempts.map((attempt) => ({
      scenarioId: attempt.scenarioId,
      scenarioName: attempt.scenarioName,
      scenarioVersion: attempt.scenarioVersion,
      session: attempt.session,
    })),
    ...publishedScenarios
      .filter(
        (publishedScenario) =>
          !attempts.some(
            (attempt) => attempt.scenarioId === publishedScenario.scenarioId,
          ),
      )
      .map((publishedScenario) => ({
        scenarioId: publishedScenario.scenarioId,
        scenarioName: publishedScenario.name,
        scenarioVersion: publishedScenario.version,
        session: undefined,
      })),
  ];
  useEffect(() => {
    api<PublishedScenario[]>("/api/scenarios")
      .then((scenarios) => {
        setPublishedScenarios(scenarios);
        const selected = scenarios.find(
          (scenario) =>
            scenario.scenarioId === scenarioId && scenario.version === version,
        );
        const first = selected ?? scenarios[0];
        if (first) {
          setScenarioId(first.scenarioId);
          setVersion(first.version);
        }
      })
      .catch((cause) =>
        setError(
          cause instanceof Error
            ? cause.message
            : "Unable to load published scenarios.",
        ),
      );
  }, []);
  async function startScenario(
    targetScenarioId: string,
    targetVersion: string,
  ) {
    if (!identity) return;
    const existing = attempts.find(
      (attempt) => attempt.scenarioId === targetScenarioId,
    );
    if (existing?.session.status === "active") {
      setSession(existing.session);
      showToast("Resumed your in-progress scenario.");
      return;
    }
    if (existing) {
      setError(
        "This scenario has already been started and cannot be started again.",
      );
      return;
    }
    setBusy(true);
    setError(undefined);
    try {
      const created = await api<Session>("/api/training-sessions", {
        method: "POST",
        body: JSON.stringify({
          scenarioId: targetScenarioId,
          scenarioVersion: targetVersion,
          traineeId: identity.userId,
        }),
      });
      setSession(created);
      await refreshAttempts();
      showToast("Training session started.");
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : "Unable to start training.",
      );
    } finally {
      setBusy(false);
    }
  }
  async function start(event: FormEvent) {
    event.preventDefault();
    await startScenario(scenarioId, version);
  }
  async function submit(event: FormEvent) {
    event.preventDefault();
    if (!session || !responseText.trim()) return;
    setBusy(true);
    setError(undefined);
    try {
      const updated = await api<Session>(
        `/api/training-sessions/${encodeURIComponent(session.sessionId)}/responses`,
        {
          method: "POST",
          body: JSON.stringify({ response: responseText.trim() }),
        },
      );
      setSession(updated);
      await refreshAttempts();
      setResponseText("");
      showToast("Response submitted for assessment.");
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : "Unable to submit response.",
      );
    } finally {
      setBusy(false);
    }
  }
  async function resume() {
    setBusy(true);
    setError(undefined);
    try {
      setSession(await api<Session>("/api/training-sessions/resume"));
      showToast("Training session resumed.");
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : "Unable to resume training.",
      );
    } finally {
      setBusy(false);
    }
  }
  async function refreshSession() {
    if (!session) return;
    setBusy(true);
    setError(undefined);
    try {
      setSession(
        await api<Session>(
          `/api/training-sessions/${encodeURIComponent(session.sessionId)}`,
        ),
      );
    } catch (cause) {
      setError(
        cause instanceof Error
          ? cause.message
          : "Unable to refresh training status.",
      );
    } finally {
      setBusy(false);
    }
  }
  function toggleVoiceInput() {
    if (listening) {
      recognitionRef.current?.stop();
      return;
    }
    const Recognition = speechRecognitionConstructor();
    if (!Recognition) {
      setError(
        "Voice input is not supported by this browser. Try the current version of Microsoft Edge or Google Chrome.",
      );
      return;
    }
    setError(undefined);
    const recognition = new Recognition();
    recognitionRef.current = recognition;
    recognition.continuous = true;
    recognition.interimResults = false;
    recognition.lang =
      speechLanguage === "browser" ? navigator.language : speechLanguage;
    recognition.onresult = (event) => {
      const transcript = Array.from(event.results)
        .slice(event.resultIndex)
        .filter((result) => result.isFinal !== false)
        .map((result) => result[0]?.transcript ?? "")
        .join(" ")
        .trim();
      if (transcript)
        setResponseText((current) =>
          current ? `${current} ${transcript}` : transcript,
        );
    };
    recognition.onerror = (event) => {
      const message =
        event.error === "not-allowed" || event.error === "service-not-allowed"
          ? "Microphone access was blocked. Allow microphone access in your browser and try again."
          : event.error === "no-speech"
            ? "No speech was detected. Please try again."
            : `Voice input stopped: ${event.error}.`;
      setError(message);
    };
    recognition.onend = () => {
      setListening(false);
      recognitionRef.current = undefined;
    };
    setListening(true);
    recognition.start();
  }
  return (
    <Box
      sx={{
        display: "grid",
        gridTemplateColumns: "minmax(0, 1fr)",
        alignItems: "start",
      }}
    >
      <Card sx={{ display: "none" }}>
        <CardContent>
          <Typography variant="overline" color="primary">
            Trainee portal
          </Typography>
          <Typography variant="h4" gutterBottom>
            Customer practice
          </Typography>
          <Typography color="text.secondary" sx={{ mb: 3 }}>
            Choose a scenario to start, resume, retry, or review your previous
            work.
          </Typography>
          <Box component="form" onSubmit={start}>
            <Stack spacing={2}>
              <TextField
                label="Selected scenario"
                value={
                  publishedScenarios.find(
                    (scenario) =>
                      scenario.scenarioId === scenarioId &&
                      scenario.version === version,
                  )?.name || "Select a scenario from My scenarios"
                }
                disabled
              />
              <Typography variant="body2" color="text.secondary">
                {publishedScenarios.find(
                  (scenario) =>
                    scenario.scenarioId === scenarioId &&
                    scenario.version === version,
                )?.description || "Select a published scenario to begin."}
              </Typography>
              <TextField
                label="Version"
                value={version}
                helperText="Set automatically from the selected published scenario."
                disabled
              />
              <TextField
                label="Trainee ID"
                value={identity?.userId ?? "Loading…"}
                disabled
              />
              <Button
                type="submit"
                variant="contained"
                size="large"
                startIcon={<PlayArrowIcon />}
                disabled={
                  !identity ||
                  busy ||
                  !publishedScenarios.length ||
                  (isSelectedScenarioLocked &&
                    selectedAttempt?.session.status !== "active")
                }
              >
                {selectedAttempt?.session.status === "active"
                  ? "Resume training"
                  : isSelectedScenarioLocked
                    ? "Already started"
                    : "Start training"}
              </Button>
              <Button
                type="button"
                variant="outlined"
                startIcon={<RefreshIcon />}
                onClick={resume}
                disabled={!identity || busy}
              >
                Resume returned session
              </Button>
            </Stack>
          </Box>
        </CardContent>
      </Card>
      <Card>
        <CardContent>
          <Stack
            direction="row"
            justifyContent="space-between"
            alignItems="start"
          >
            <Box>
              <Typography variant="overline" color="primary">
                Live scenario
              </Typography>
              <Typography variant="h4">
                {session
                  ? `State ${session.currentStateId}`
                  : "My scenario - Ready to start"}
              </Typography>
            </Box>
            {session && (
              <Chip
                label={label(session.status)}
                color={statusColor(session.status)}
              />
            )}
          </Stack>
          {session && (
            <Button
              size="small"
              sx={{ mt: 1 }}
              onClick={() => {
                setSession(undefined);
                setResponseText("");
              }}
            >
              Back to scenario list
            </Button>
          )}
          <ErrorAlert error={error} />
          {busy && <LinearProgress sx={{ mt: 2 }} />}
          {session ? (
            <Stack spacing={2} sx={{ mt: 3 }}>
              <Alert severity="info">
                {session.customerMessage ||
                  "The scenario is ready for your response."}
              </Alert>
              {session.feedback && (
                <Alert
                  severity={
                    session.status === "needs_review" ? "warning" : "success"
                  }
                >
                  {session.feedback}
                </Alert>
              )}
              <Typography variant="body2" color="text.secondary">
                Attempt {session.attempt} · Latest score{" "}
                {score(session.latestScore)}
              </Typography>
              {session.status === "active" ? (
                <Box component="form" onSubmit={submit}>
                  <Stack spacing={2}>
                    <TextField
                      label="Your response"
                      multiline
                      minRows={5}
                      value={responseText}
                      onChange={(e) => setResponseText(e.target.value)}
                      required
                    />
                    <Stack
                      direction={{ xs: "column", sm: "row" }}
                      spacing={1}
                      alignItems={{ sm: "center" }}
                    >
                      <Select
                        size="small"
                        value={speechLanguage}
                        onChange={(e) => setSpeechLanguage(e.target.value)}
                        disabled={listening || busy}
                        inputProps={{ "aria-label": "Voice input language" }}
                      >
                        <MenuItem value="browser">
                          Use browser language
                        </MenuItem>
                        <MenuItem value="en-AU">English (Australia)</MenuItem>
                        <MenuItem value="en-US">
                          English (United States)
                        </MenuItem>
                        <MenuItem value="zh-CN">Chinese, Simplified</MenuItem>
                        <MenuItem value="zh-TW">Chinese, Traditional</MenuItem>
                        <MenuItem value="ja-JP">Japanese</MenuItem>
                      </Select>
                      <Button
                        type="button"
                        variant={listening ? "contained" : "outlined"}
                        color={listening ? "error" : "primary"}
                        startIcon={listening ? <StopIcon /> : <MicIcon />}
                        onClick={toggleVoiceInput}
                        disabled={busy || !speechSupported}
                      >
                        {listening ? "Stop listening" : "Speak response"}
                      </Button>
                    </Stack>
                    {speechSupported ? (
                      <Typography variant="caption" color="text.secondary">
                        Speak in the selected language. Review or edit the
                        transcribed text before submitting.
                      </Typography>
                    ) : (
                      <Alert severity="info">
                        Voice input is available in current Microsoft Edge and
                        Google Chrome. You can still type your response.
                      </Alert>
                    )}
                    <Button
                      type="submit"
                      variant="contained"
                      disabled={busy || !responseText.trim()}
                    >
                      Submit response
                    </Button>
                  </Stack>
                </Box>
              ) : (
                <Stack spacing={1}>
                  <Alert
                    severity={
                      session.status === "needs_review" ? "warning" : "success"
                    }
                  >
                    {session.status === "needs_review"
                      ? "Your trainer is reviewing this state. Once it is returned, refresh this session or use Resume returned session."
                      : `This session is ${label(session.status)}.`}
                  </Alert>
                  <Button
                    variant="outlined"
                    startIcon={<RefreshIcon />}
                    onClick={refreshSession}
                    disabled={busy}
                  >
                    Refresh session status
                  </Button>
                </Stack>
              )}
            </Stack>
          ) : (
            <TableContainer
              sx={{ mt: 3, border: 1, borderColor: "divider", borderRadius: 1 }}
            >
              <Table size="small" aria-label="My scenarios">
                <TableHead>
                  <TableRow>
                    <TableCell>Scenario</TableCell>
                    <TableCell>Version</TableCell>
                    <TableCell>Started</TableCell>
                    <TableCell>Current status</TableCell>
                    <TableCell>Current state</TableCell>
                    <TableCell>State attempt</TableCell>
                    <TableCell>Current score</TableCell>
                    <TableCell align="right">Action</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {scenarioRows
                    .slice(
                      scenarioPage * scenariosPerPage,
                      (scenarioPage + 1) * scenariosPerPage,
                    )
                    .map((row) => {
                      const currentSession = row.session;
                      const status = currentSession?.status ?? "available";
                      const action =
                        currentSession?.status === "active"
                          ? "Resume"
                          : currentSession
                            ? "Already started"
                            : "Start";
                      return (
                        <TableRow
                          hover
                          key={
                            currentSession?.sessionId ??
                            `${row.scenarioId}@@${row.scenarioVersion}`
                          }
                          selected={
                            currentSession?.sessionId === selectedAttemptId
                          }
                          onClick={() => {
                            setScenarioId(row.scenarioId);
                            setVersion(row.scenarioVersion);
                            setSelectedAttemptId(currentSession?.sessionId);
                          }}
                          sx={{ cursor: "pointer" }}
                        >
                          <TableCell>{row.scenarioName}</TableCell>
                          <TableCell>{row.scenarioVersion}</TableCell>
                          <TableCell>
                            {dateTime(currentSession?.startedAtUtc)}
                          </TableCell>
                          <TableCell>
                            <Chip
                              size="small"
                              label={label(status)}
                              color={statusColor(status)}
                            />
                          </TableCell>
                          <TableCell>
                            {currentSession?.currentStateId || "—"}
                          </TableCell>
                          <TableCell>
                            {currentSession?.attempt ?? "—"}
                          </TableCell>
                          <TableCell>
                            {score(currentSession?.latestScore)}
                          </TableCell>
                          <TableCell align="right">
                            <Button
                              size="small"
                              disabled={
                                Boolean(
                                  currentSession &&
                                  currentSession.status !== "active",
                                ) || busy
                              }
                              onClick={(event) => {
                                event.stopPropagation();
                                void startScenario(
                                  row.scenarioId,
                                  row.scenarioVersion,
                                );
                              }}
                            >
                              {action}
                            </Button>
                          </TableCell>
                        </TableRow>
                      );
                    })}
                  {!scenarioRows.length && (
                    <EmptyRow
                      colSpan={8}
                      text="No published scenarios are available yet."
                    />
                  )}
                </TableBody>
              </Table>
              <TablePagination
                component="div"
                count={scenarioRows.length}
                page={scenarioPage}
                rowsPerPage={scenariosPerPage}
                rowsPerPageOptions={[scenariosPerPage]}
                onPageChange={(_, page) => setScenarioPage(page)}
              />
            </TableContainer>
          )}
        </CardContent>
      </Card>
    </Box>
  );
}

export function TrainerWorkspace() {
  const [identity, setIdentity] = useState<Identity>();
  const [sessions, setSessions] = useState<Session[]>([]);
  const [selected, setSelected] = useState<Session>();
  const [detailView, setDetailView] = useState<"history" | "report">("history");
  const [filter, setFilter] = useState("");
  const [search, setSearch] = useState("");
  const [error, setError] = useState<string>();
  const [busy, setBusy] = useState(false);
  const [decision, setDecision] = useState("return_to_trainee");
  const [notes, setNotes] = useState("");
  const refresh = useCallback(async () => {
    setBusy(true);
    setError(undefined);
    try {
      const data = (await api<Session[]>("/api/trainer/sessions")).map(
        trainerSessionPresentation,
      );
      setSessions(data);
      setSelected((current) =>
        current
          ? (data.find((item) => item.sessionId === current.sessionId) ??
            current)
          : undefined,
      );
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : "Unable to load sessions.",
      );
    } finally {
      setBusy(false);
    }
  }, []);
  useEffect(() => {
    getIdentity().then((value) => value && setIdentity(value));
    refresh();
  }, [refresh]);
  async function openSession(id: string) {
    setBusy(true);
    setError(undefined);
    try {
      const session = trainerSessionPresentation(
        await api<Session>(`/api/trainer/sessions/${encodeURIComponent(id)}`),
      );
      setSelected(session);
      setDetailView(isCompletedSession(session.status) ? "report" : "history");
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : "Unable to load session.",
      );
    } finally {
      setBusy(false);
    }
  }
  async function review(event: FormEvent) {
    event.preventDefault();
    if (!selected) return;
    setBusy(true);
    setError(undefined);
    try {
      const result = await api<Session>(
        `/api/trainer/sessions/${encodeURIComponent(selected.sessionId)}/review`,
        {
          method: "POST",
          body: JSON.stringify({
            reviewerId: identity?.userId ?? "Current trainer",
            decision,
            notes: notes || null,
          }),
        },
      );
      setSelected(trainerSessionPresentation(result));
      setNotes("");
      await refresh();
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : "Unable to record review.",
      );
    } finally {
      setBusy(false);
    }
  }
  async function regenerateReport() {
    if (!selected) return;
    setBusy(true);
    setError(undefined);
    try {
      const completedReport = await api<CompletedReport>(
        `/api/trainer/sessions/${encodeURIComponent(selected.sessionId)}/completed-report/regenerate`,
        { method: "POST" },
      );
      setSelected({ ...selected, completedReport });
    } catch (cause) {
      setError(
        cause instanceof Error
          ? cause.message
          : "Unable to regenerate the AI report.",
      );
    } finally {
      setBusy(false);
    }
  }
  const counts = {
    all: sessions.length,
    active: sessions.filter((item) => item.status === "active").length,
    review: sessions.filter((item) => item.status === "needs_review").length,
    completed: sessions.filter((item) => isCompletedSession(item.status))
      .length,
  };
  const visibleSessions = sessions.filter((item) => {
    const matchesStatus = !filter || item.status === filter;
    const searchable = `${item.traineeId} ${item.scenarioName ?? ""} ${item.currentStateId}`.toLowerCase();
    return matchesStatus && searchable.includes(search.trim().toLowerCase());
  });
  return (
    <Stack spacing={3}>
      <Box>
        <Typography variant="overline" color="primary">
          Trainer portal
        </Typography>
        <Typography variant="h4">Session Review</Typography>
        <Typography color="text.secondary">
          Newest sessions are shown first. Open a session to review evidence and
          return a failed state to the trainee.
        </Typography>
      </Box>
      <Box
        sx={{
          display: "grid",
          gridTemplateColumns: { xs: "repeat(2, 1fr)", md: "repeat(4, 1fr)" },
          gap: 2,
        }}
      >
        <Metric label="All sessions" value={counts.all} />
        <Metric label="Active" value={counts.active} />
        <Metric label="Needs review" value={counts.review} attention />
        <Metric label="Completed" value={counts.completed} />
      </Box>
      <Box
        sx={{
          display: "grid",
          gridTemplateColumns: {
            xs: "1fr",
            lg: "1fr",
          },
          gap: 3,
        }}
      >
        <Card sx={{ display: selected ? "none" : "block" }}>
          <CardContent>
            <Stack
              direction="row"
              justifyContent="space-between"
              alignItems="center"
              sx={{ mb: 2 }}
            >
              <Box>
                <Typography variant="h6">All sessions</Typography>
                <Typography variant="body2" color="text.secondary">
                  Open a session to inspect its conversation, state history, and
                  review actions.
                </Typography>
              </Box>
              <Button
                size="small"
                startIcon={<RefreshIcon />}
                onClick={refresh}
                disabled={busy}
              >
                Refresh
              </Button>
            </Stack>
            <Stack
              direction={{ xs: "column", sm: "row" }}
              spacing={1.5}
              sx={{ mb: 2 }}
            >
              <FormControl size="small" sx={{ minWidth: 180 }}>
                <InputLabel id="trainer-session-status">Status</InputLabel>
                <Select
                  labelId="trainer-session-status"
                  label="Status"
                  value={filter}
                  onChange={(e) => setFilter(e.target.value)}
                >
                  <MenuItem value="">All statuses</MenuItem>
                  <MenuItem value="needs_review">Needs review</MenuItem>
                  <MenuItem value="active">Active</MenuItem>
                  <MenuItem value="completed">Completed</MenuItem>
                  <MenuItem value="completed_with_gaps">
                    Completed with gaps
                  </MenuItem>
                  <MenuItem value="reviewed">Reviewed</MenuItem>
                </Select>
              </FormControl>
              <TextField
                size="small"
                label="Search trainee or state"
                value={search}
                onChange={(e) => setSearch(e.target.value)}
              />
            </Stack>
            <TableContainer>
              <Table size="small" sx={{ minWidth: 860 }}>
                <TableHead>
                  <TableRow>
                    <TableCell>Trainee</TableCell>
                    <TableCell>Scenario name</TableCell>
                    <TableCell>Version</TableCell>
                    <TableCell>Current state</TableCell>
                    <TableCell align="right">Score</TableCell>
                    <TableCell>Started</TableCell>
                    <TableCell>Finished</TableCell>
                    <TableCell>Status</TableCell>
                    <TableCell align="right">Action</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {visibleSessions.map((item) => (
                    <TableRow key={item.sessionId} hover>
                      <TableCell>{item.traineeDisplayName ?? item.traineeId}</TableCell>
                      <TableCell>{item.scenarioName ?? "—"}</TableCell>
                      <TableCell>{item.scenarioVersion ?? "—"}</TableCell>
                      <TableCell>{item.currentStateId}</TableCell>
                      <TableCell align="right">
                        {score(item.latestScore)}
                      </TableCell>
                      <TableCell>{dateTime(item.startedAtUtc)}</TableCell>
                      <TableCell>{dateTime(item.completedAtUtc)}</TableCell>
                      <TableCell>
                        <Chip
                          size="small"
                          label={label(item.status)}
                          color={statusColor(item.status)}
                        />
                      </TableCell>
                      <TableCell align="right">
                        <Button
                          size="small"
                          variant={
                            item.status === "needs_review"
                              ? "contained"
                              : "outlined"
                          }
                          onClick={() => openSession(item.sessionId)}
                        >
                          {item.status === "needs_review"
                            ? "Review"
                            : isCompletedSession(item.status)
                              ? "View report"
                              : "View"}
                        </Button>
                      </TableCell>
                    </TableRow>
                  ))}
                  {!visibleSessions.length && (
                    <EmptyRow
                      colSpan={9}
                      text="No sessions match the selected filters."
                    />
                  )}
                </TableBody>
              </Table>
            </TableContainer>
          </CardContent>
        </Card>
        <Card sx={{ display: selected ? "block" : "none", width: "100%" }}>
          <CardContent>
            {selected ? (
              <Stack spacing={2}>
                <Stack
                  direction="row"
                  justifyContent="space-between"
                  alignItems="start"
                >
                  <Box>
                    <Typography variant="overline" color="primary">
                      Session detail
                    </Typography>
                    <Typography variant="h5">{selected.traineeDisplayName ?? selected.traineeId}</Typography>
                    <Typography variant="body2" color="text.secondary">
                      {selected.scenarioName ?? "Scenario not recorded"}
                      {selected.scenarioVersion
                        ? ` · Version ${selected.scenarioVersion}`
                        : ""}
                    </Typography>
                  </Box>
                  <Chip
                    label={label(selected.status)}
                    color={statusColor(selected.status)}
                  />
                </Stack>
                <Button
                  size="small"
                  onClick={() => setSelected(undefined)}
                  sx={{ alignSelf: "start" }}
                >
                  Back to session list
                </Button>
                {isCompletedSession(selected.status) && (
                  <Stack direction="row" spacing={1}>
                    <Button
                      size="small"
                      variant={
                        detailView === "report" ? "contained" : "outlined"
                      }
                      onClick={() => setDetailView("report")}
                    >
                      Session report
                    </Button>
                    <Button
                      size="small"
                      variant={
                        detailView === "history" ? "contained" : "outlined"
                      }
                      onClick={() => setDetailView("history")}
                    >
                      View history
                    </Button>
                  </Stack>
                )}
                <Stack
                  direction="row"
                  spacing={2}
                  useFlexGap
                  sx={{ flexWrap: "wrap" }}
                >
                  <Typography variant="caption" color="text.secondary">
                    <b>State:</b> {selected.currentStateId}
                  </Typography>
                  <Typography variant="caption" color="text.secondary">
                    <b>Attempt:</b> {selected.attempt}
                  </Typography>
                  <Typography variant="caption" color="text.secondary">
                    <b>Latest score:</b> {score(selected.latestScore)}
                  </Typography>
                  <Typography variant="caption" color="text.secondary">
                    <b>Started:</b> {dateTime(selected.startedAtUtc)}
                  </Typography>
                  <Typography variant="caption" color="text.secondary">
                    <b>Finished:</b> {dateTime(selected.completedAtUtc)}
                  </Typography>
                </Stack>
                {selected.feedback && (
                  <Alert
                    severity={
                      selected.status === "needs_review" ? "warning" : "info"
                    }
                  >
                    {selected.feedback}
                  </Alert>
                )}
                <Divider />
                <Box
                  sx={{
                    display: "grid",
                    gridTemplateColumns: {
                      xs: "1fr",
                      lg: "minmax(260px, .55fr) minmax(0, 1.45fr)",
                    },
                    gap: 3,
                    alignItems: "start",
                  }}
                >
                  <Card
                    variant="outlined"
                    sx={{ gridColumn: { lg: 1 }, gridRow: { lg: 1 } }}
                  >
                    <CardContent>
                      <Typography variant="h6">Review decision</Typography>
                      {selected.status !== "needs_review" &&
                        !selected.trainerReview && (
                          <Typography
                            variant="body2"
                            color="text.secondary"
                            sx={{ mt: 2 }}
                          >
                            This session does not currently require a trainer
                            decision.
                          </Typography>
                        )}
                      {selected.trainerReview && (
                        <Alert severity="success" sx={{ mt: 2 }}>
                          Reviewed by {selected.trainerReviewerDisplayName ?? "Trainer"}:{" "}
                          {label(selected.trainerReview.decision)}.{" "}
                          {selected.trainerReview.notes}
                        </Alert>
                      )}
                      {selected.status === "needs_review" && (
                        <Box component="form" onSubmit={review} sx={{ mt: 2 }}>
                          <Stack spacing={2}>
                            <Alert severity="warning">
                              This session requires a trainer decision before
                              the trainee can continue.
                            </Alert>
                            <FormControl fullWidth>
                              <InputLabel id="trainer-review-decision">
                                Decision
                              </InputLabel>
                              <Select
                                labelId="trainer-review-decision"
                                label="Decision"
                                value={decision}
                                onChange={(e) => setDecision(e.target.value)}
                              >
                                <MenuItem value="return_to_trainee">
                                  Return to the configured start state
                                </MenuItem>
                                <MenuItem value="coaching_required">
                                  Close with coaching required
                                </MenuItem>
                                <MenuItem value="approved">
                                  Approve session
                                </MenuItem>
                              </Select>
                            </FormControl>
                            <TextField
                              label={
                                decision === "return_to_trainee"
                                  ? "Coaching comments for trainee"
                                  : "Review notes"
                              }
                              helperText={
                                decision === "return_to_trainee"
                                  ? "The trainee will see these comments before restarting."
                                  : undefined
                              }
                              multiline
                              minRows={4}
                              value={notes}
                              onChange={(e) => setNotes(e.target.value)}
                            />
                            <Button
                              type="submit"
                              variant="contained"
                              startIcon={<SaveIcon />}
                              disabled={busy}
                            >
                              Record trainer review
                            </Button>
                          </Stack>
                        </Box>
                      )}
                    </CardContent>
                  </Card>
                  {isCompletedSession(selected.status) &&
                    detailView === "report" && (
                      <Box sx={{ gridColumn: { lg: 2 }, gridRow: { lg: 1 } }}>
                        <Typography variant="h6">
                          Completed session report
                        </Typography>
                        <Typography
                          variant="body2"
                          color="text.secondary"
                          sx={{ mb: 2 }}
                        >
                          Final outcome for this completed training session.
                        </Typography>
                        <Stack
                          direction={{ xs: "column", sm: "row" }}
                          spacing={1}
                          justifyContent="space-between"
                          alignItems={{ sm: "center" }}
                          sx={{ mb: 2 }}
                        >
                          {selected.completedReport ? (
                            <Alert
                              severity={
                                selected.completedReport.generatedBy ===
                                "openai"
                                  ? "success"
                                  : "info"
                              }
                            >
                              Report generated by{" "}
                              {selected.completedReport.generatedBy === "openai"
                                ? "OpenAI"
                                : "the system fallback"}{" "}
                              at{" "}
                              {dateTime(
                                selected.completedReport.generatedAtUtc,
                              )}
                              .
                            </Alert>
                          ) : (
                            <Alert severity="info">
                              The saved report is being prepared.
                            </Alert>
                          )}
                          <Button
                            size="small"
                            variant="outlined"
                            startIcon={<RefreshIcon />}
                            onClick={regenerateReport}
                            disabled={busy}
                          >
                            Regenerate AI report
                          </Button>
                        </Stack>
                        <Stack spacing={2}>
                          <Card variant="outlined">
                            <CardContent>
                              <Typography variant="subtitle2">
                                Outcome summary
                              </Typography>
                              <Stack spacing={0.5} sx={{ mt: 1 }}>
                                <Typography variant="body2">
                                  Final-state score: {score(selected.latestScore)}/100
                                </Typography>
                                <Typography variant="body2">
                                  Attempts: {selected.attempt}
                                </Typography>
                                <Typography variant="body2">
                                  Interactions: {selected.interactions.length}
                                </Typography>
                                <Typography variant="body2">
                                  Completed: {dateTime(selected.completedAtUtc)}
                                </Typography>
                              </Stack>
                            </CardContent>
                          </Card>
                          <SessionAssessmentAverages
                            interactions={selected.interactions}
                          />
                          <Card variant="outlined">
                            <CardContent>
                              <Typography variant="subtitle2">
                                Strengths and next practice
                              </Typography>
                              <Typography
                                variant="body2"
                                color="text.secondary"
                                sx={{ mt: 0.5 }}
                              >
                                The score bars above quantify the measures that
                                underpin these coaching notes.
                              </Typography>
                              <Stack spacing={1} sx={{ mt: 1 }}>
                                {(
                                  selected.completedReport?.strengths ?? []
                                ).map((item) => (
                                  <Typography key={item} variant="body2">
                                    Strength: {item}
                                  </Typography>
                                ))}
                                {(
                                  selected.completedReport?.developmentAreas ??
                                  []
                                ).map((item) => (
                                  <Typography key={item} variant="body2">
                                    Development area: {item}
                                  </Typography>
                                ))}
                                {(
                                  selected.completedReport
                                    ?.recommendedNextSteps ?? []
                                ).map((item) => (
                                  <Typography key={item} variant="body2">
                                    Next step: {item}
                                  </Typography>
                                ))}
                              </Stack>
                            </CardContent>
                          </Card>
                          {(selected.learningGaps?.length ?? 0) > 0 && (
                            <Card variant="outlined">
                              <CardContent>
                                <Typography variant="subtitle2">
                                  Learning gaps to practise
                                </Typography>
                                <Stack spacing={1.25} sx={{ mt: 1 }}>
                                  {selected.learningGaps?.map((gap) => (
                                    <Box
                                      key={`${gap.stateId}-${gap.recordedAtUtc}`}
                                    >
                                      <Typography variant="body2">
                                        {gap.stateId}: {gap.stateAttempts} state
                                        attempts, scores {gap.scores.join(", ")}
                                        .
                                      </Typography>
                                      <Typography
                                        variant="body2"
                                        color="text.secondary"
                                      >
                                        Unmet measures:{" "}
                                        {gap.unmetEvidence
                                          .map(
                                            (evidence) =>
                                              evidence.measurementId,
                                          )
                                          .join(", ") || "Not recorded"}
                                        . {gap.assessmentFeedback}
                                      </Typography>
                                    </Box>
                                  ))}
                                </Stack>
                              </CardContent>
                            </Card>
                          )}
                          <Card variant="outlined">
                            <CardContent>
                              <Typography variant="subtitle2">
                                Performance summary
                              </Typography>
                              <Typography variant="body2" sx={{ mt: 1 }}>
                                {selected.completedReport?.performanceSummary ||
                                  selected.latestAssessment?.feedback ||
                                  selected.feedback ||
                                  "No final feedback is available."}
                              </Typography>
                            </CardContent>
                          </Card>
                          <Card variant="outlined">
                            <CardContent>
                              <Typography variant="subtitle2">
                                Interaction assessment
                              </Typography>
                              <Stack spacing={1.5} sx={{ mt: 1 }}>
                                {selected.interactions.map(
                                  (interaction, index) => {
                                    const reportInteraction =
                                      selected.completedReport?.interactions.find(
                                        (item) =>
                                          item.interactionId ===
                                          interaction.interactionId,
                                      );
                                    return (
                                      <Box
                                        key={interaction.interactionId}
                                        sx={{
                                          pb: 1.5,
                                          borderBottom:
                                            index ===
                                            selected.interactions.length - 1
                                              ? 0
                                              : 1,
                                          borderColor: "divider",
                                        }}
                                      >
                                        <Typography variant="body2">
                                          {reportInteraction?.summary ??
                                            interactionSummary(
                                              interaction,
                                              index,
                                            )}
                                        </Typography>
                                        <MeasureScoreBars
                                          evidence={
                                            interaction.assessment?.evidence ?? []
                                          }
                                          compact
                                        />
                                      </Box>
                                    );
                                  },
                                )}
                                {!selected.interactions.length && (
                                  <Typography
                                    variant="body2"
                                    color="text.secondary"
                                  >
                                    No interaction assessments are available.
                                  </Typography>
                                )}
                              </Stack>
                            </CardContent>
                          </Card>
                          <Card variant="outlined">
                            <CardContent>
                              <Typography variant="subtitle2">
                                Final-state measure and evidence
                              </Typography>
                              <Typography
                                variant="body2"
                                color="text.secondary"
                                sx={{ mt: 0.5 }}
                              >
                                Evidence from the final interaction. Session-wide
                                measure averages appear above.
                              </Typography>
                              <Stack spacing={1} sx={{ mt: 1 }}>
                                <MeasureScoreBars
                                  evidence={
                                    selected.latestAssessment?.evidence ?? []
                                  }
                                />
                                {!selected.latestAssessment?.evidence
                                  .length && (
                                  <Typography
                                    variant="body2"
                                    color="text.secondary"
                                  >
                                    No final measure evidence is available.
                                  </Typography>
                                )}
                              </Stack>
                            </CardContent>
                          </Card>
                        </Stack>
                      </Box>
                    )}
                  <Box
                    sx={{
                      display: detailView === "history" ? "block" : "none",
                      gridColumn: { lg: 2 },
                      gridRow: { lg: 1 },
                    }}
                  >
                    <Typography variant="h6">Interaction history</Typography>
                    <Typography
                      variant="body2"
                      color="text.secondary"
                      sx={{ mb: 2 }}
                    >
                      Customer messages, trainee responses, state progression,
                      and assessment results.
                    </Typography>
                    <Stack spacing={2}>
                      {selected.interactions.map((item) => (
                        <Card key={item.interactionId} variant="outlined">
                          <CardContent>
                            <Stack
                              direction="row"
                              justifyContent="space-between"
                              alignItems="center"
                              spacing={1}
                            >
                              <Typography variant="subtitle2">
                                State {item.stateId}
                              </Typography>
                              <Chip
                                size="small"
                                label={`Attempt ${item.attempt}`}
                                variant="outlined"
                              />
                            </Stack>
                            <Typography
                              variant="body2"
                              sx={{ mt: 2, fontWeight: 700 }}
                            >
                              Customer
                            </Typography>
                            <Typography variant="body2" color="text.secondary">
                              {item.customerMessage ||
                                "No customer message was recorded for this interaction."}
                            </Typography>
                            <Typography
                              variant="body2"
                              sx={{ mt: 2, fontWeight: 700 }}
                            >
                              Trainee
                            </Typography>
                            <Typography variant="body2">
                              {item.response || "No response"}
                            </Typography>
                            <Typography
                              variant="body2"
                              sx={{ mt: 1 }}
                              color="text.secondary"
                            >
                              {dateTime(item.submittedAtUtc)} ·{" "}
                              {label(item.outcome)}
                              {item.retryReason ? ` (${item.retryReason})` : ""}
                            </Typography>
                            {item.assessment && (
                              <>
                                <Alert severity="info" sx={{ mt: 2 }}>
                                  Score: {item.assessment.overallScore}.{" "}
                                  {item.assessment.feedback}
                                </Alert>
                                <MeasureScoreBars
                                  evidence={item.assessment.evidence}
                                  compact
                                />
                              </>
                            )}
                          </CardContent>
                        </Card>
                      ))}
                      {!selected.interactions.length && (
                        <Typography color="text.secondary">
                          No trainee interactions have been recorded yet.
                        </Typography>
                      )}
                    </Stack>
                  </Box>
                </Box>
              </Stack>
            ) : (
              <Typography
                color="text.secondary"
                sx={{ py: 10, textAlign: "center" }}
              >
                Select a session to inspect its details.
              </Typography>
            )}
            <ErrorAlert error={error} />
          </CardContent>
        </Card>
      </Box>
    </Stack>
  );
}

function LegacyTrainerWorkspace() {
  const [identity, setIdentity] = useState<Identity>();
  const [sessions, setSessions] = useState<Session[]>([]);
  const [selected, setSelected] = useState<Session>();
  const [filter, setFilter] = useState("");
  const [error, setError] = useState<string>();
  const [busy, setBusy] = useState(false);
  const [decision, setDecision] = useState("coaching_required");
  const [notes, setNotes] = useState("");
  const refresh = useCallback(async () => {
    setBusy(true);
    setError(undefined);
    try {
      const data = await api<Session[]>(
        `/api/trainer/sessions${filter ? `?status=${encodeURIComponent(filter)}` : ""}`,
      );
      setSessions(data);
      setSelected((current) =>
        current
          ? data.find((item) => item.sessionId === current.sessionId)
          : undefined,
      );
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : "Unable to load sessions.",
      );
    } finally {
      setBusy(false);
    }
  }, [filter]);
  useEffect(() => {
    getIdentity().then((value) => value && setIdentity(value));
    refresh();
  }, [refresh]);
  async function openSession(id: string) {
    try {
      setSelected(
        await api<Session>(`/api/trainer/sessions/${encodeURIComponent(id)}`),
      );
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : "Unable to load session.",
      );
    }
  }
  async function review(event: FormEvent) {
    event.preventDefault();
    if (!selected) return;
    setBusy(true);
    try {
      const result = await api<Session>(
        `/api/trainer/sessions/${encodeURIComponent(selected.sessionId)}/review`,
        {
          method: "POST",
          body: JSON.stringify({
            reviewerId: identity?.userId ?? "Current trainer",
            decision,
            notes: notes || null,
          }),
        },
      );
      setSelected(result);
      setNotes("");
      await refresh();
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : "Unable to record review.",
      );
    } finally {
      setBusy(false);
    }
  }
  const counts = {
    all: sessions.length,
    active: sessions.filter((item) => item.status === "active").length,
    review: sessions.filter((item) => item.status === "needs_review").length,
    completed: sessions.filter((item) => item.status === "completed").length,
  };
  if (selected?.status === "needs_review")
    return (
      <Stack spacing={3}>
        <Stack
          direction="row"
          justifyContent="space-between"
          alignItems="center"
        >
          <Box>
            <Typography variant="overline" color="primary">
              Trainer portal
            </Typography>
            <Typography variant="h4">Return session to trainee</Typography>
            <Typography color="text.secondary">
              Review the failed state, record coaching, then return this same
              session to the trainee.
            </Typography>
          </Box>
          <Button variant="outlined" onClick={() => setSelected(undefined)}>
            Back to queue
          </Button>
        </Stack>
        <Card>
          <CardContent>
            <Stack spacing={2}>
              <Stack
                direction="row"
                justifyContent="space-between"
                alignItems="center"
              >
                <Typography variant="h5">
                  Session for {selected.traineeId}
                </Typography>
                <Chip label="Needs review" color="warning" />
              </Stack>
              <Box
                sx={{
                  display: "grid",
                  gridTemplateColumns: { xs: "1fr", sm: "repeat(3, 1fr)" },
                  gap: 1,
                }}
              >
                <Metric label="Failed state" value={selected.currentStateId} />
                <Metric label="Final attempt" value={selected.attempt} />
                <Metric
                  label="Latest score"
                  value={score(selected.latestScore)}
                />
              </Box>
              {selected.feedback && (
                <Alert severity="warning">{selected.feedback}</Alert>
              )}
              <Typography variant="h6">Interaction history</Typography>
              {selected.interactions.map((item) => (
                <Card key={item.interactionId} variant="outlined">
                  <CardContent>
                    <Typography variant="body2">
                      <b>Trainee:</b> {item.response || "No response"}
                    </Typography>
                    {item.customerMessage && (
                      <Typography variant="body2" sx={{ mt: 1 }}>
                        <b>Customer:</b> {item.customerMessage}
                      </Typography>
                    )}
                    <Typography
                      variant="body2"
                      sx={{ mt: 1 }}
                      color="text.secondary"
                    >
                      Decision: {label(item.outcome)}
                      {item.retryReason ? ` (${item.retryReason})` : ""}
                    </Typography>
                    {item.assessment && (
                      <Typography variant="body2" sx={{ mt: 1 }}>
                        Score: {item.assessment.overallScore} ·{" "}
                        {item.assessment.evidence
                          .map(
                            (e) =>
                              `${e.measurementId}: ${e.met ? "met" : "not met"}`,
                          )
                          .join(" · ")}
                      </Typography>
                    )}
                  </CardContent>
                </Card>
              ))}
              <Divider />
              <Box component="form" onSubmit={review}>
                <Stack spacing={2}>
                  <Typography variant="h6">Review decision</Typography>
                  <Select
                    value={decision}
                    onChange={(e) => setDecision(e.target.value)}
                  >
                    <MenuItem value="return_to_trainee">
                      Return to trainee for another attempt
                    </MenuItem>
                    <MenuItem value="coaching_required">
                      Close with coaching required
                    </MenuItem>
                    <MenuItem value="approved">Approve session</MenuItem>
                  </Select>
                  <TextField
                    label={
                      decision === "return_to_trainee"
                        ? "Coaching comments for trainee"
                        : "Review notes"
                    }
                    multiline
                    minRows={3}
                    value={notes}
                    onChange={(e) => setNotes(e.target.value)}
                    helperText={
                      decision === "return_to_trainee"
                        ? "These comments will be shown to the trainee when this state is returned."
                        : undefined
                    }
                  />
                  <Button
                    type="submit"
                    variant="contained"
                    startIcon={<SaveIcon />}
                    disabled={busy}
                  >
                    Record trainer review
                  </Button>
                </Stack>
              </Box>
            </Stack>
            <ErrorAlert error={error} />
          </CardContent>
        </Card>
      </Stack>
    );
  return (
    <Stack spacing={3}>
      <Box>
        <Typography variant="overline" color="primary">
          Trainer portal
        </Typography>
        <Typography variant="h4">Session Review</Typography>
        <Typography color="text.secondary">
          Inspect organisation sessions, evidence, and outstanding review
          actions.
        </Typography>
      </Box>
      <Box
        sx={{
          display: "grid",
          gridTemplateColumns: { xs: "repeat(2, 1fr)", md: "repeat(4, 1fr)" },
          gap: 2,
        }}
      >
        <Metric label="All sessions" value={counts.all} />
        <Metric label="Active" value={counts.active} />
        <Metric label="Needs review" value={counts.review} attention />
        <Metric label="Completed" value={counts.completed} />
      </Box>
      <Box
        sx={{
          display: "grid",
          gridTemplateColumns: {
            xs: "1fr",
            lg: "minmax(330px, .8fr) minmax(0, 1.2fr)",
          },
          gap: 3,
        }}
      >
        <Card>
          <CardContent>
            <Stack
              direction="row"
              justifyContent="space-between"
              alignItems="center"
              sx={{ mb: 2 }}
            >
              <Typography variant="h6">Sessions</Typography>
              <Button
                size="small"
                startIcon={<RefreshIcon />}
                onClick={refresh}
                disabled={busy}
              >
                Refresh
              </Button>
            </Stack>
            <FormGroup>
              <Select
                value={filter}
                onChange={(e) => setFilter(e.target.value)}
                size="small"
              >
                <MenuItem value="">All sessions</MenuItem>
                <MenuItem value="needs_review">Needs review</MenuItem>
                <MenuItem value="active">Active</MenuItem>
                <MenuItem value="completed">Completed</MenuItem>
                <MenuItem value="reviewed">Reviewed</MenuItem>
              </Select>
            </FormGroup>
            <Stack spacing={1} sx={{ mt: 2 }}>
              {sessions.map((item) => (
                <Button
                  key={item.sessionId}
                  variant={
                    selected?.sessionId === item.sessionId
                      ? "contained"
                      : "outlined"
                  }
                  color="inherit"
                  onClick={() => openSession(item.sessionId)}
                  sx={{
                    textAlign: "left",
                    justifyContent: "space-between",
                    textTransform: "none",
                    py: 1.25,
                  }}
                >
                  <Box>
                    <Typography variant="body2">{item.traineeId}</Typography>
                    <Typography variant="caption">
                      {item.currentStateId} · attempt {item.attempt} · score{" "}
                      {score(item.latestScore)}
                    </Typography>
                  </Box>
                  <Chip
                    size="small"
                    label={label(item.status)}
                    color={statusColor(item.status)}
                  />
                </Button>
              ))}
              {!sessions.length && (
                <Typography
                  color="text.secondary"
                  sx={{ py: 4, textAlign: "center" }}
                >
                  No sessions match this filter.
                </Typography>
              )}
            </Stack>
          </CardContent>
        </Card>
        <Card>
          <CardContent>
            {selected ? (
              <Stack spacing={2}>
                <Stack direction="row" justifyContent="space-between">
                  <Box>
                    <Typography variant="overline" color="primary">
                      Evidence review
                    </Typography>
                    <Typography variant="h5">
                      Session for {selected.traineeId}
                    </Typography>
                  </Box>
                  <Chip
                    label={label(selected.status)}
                    color={statusColor(selected.status)}
                  />
                </Stack>
                <Box
                  sx={{
                    display: "grid",
                    gridTemplateColumns: "repeat(3, 1fr)",
                    gap: 1,
                  }}
                >
                  <Metric
                    label="Current state"
                    value={selected.currentStateId}
                  />
                  <Metric label="Attempt" value={selected.attempt} />
                  <Metric
                    label="Latest score"
                    value={score(selected.latestScore)}
                  />
                </Box>
                {selected.feedback && (
                  <Alert severity="info">{selected.feedback}</Alert>
                )}
                <Divider />
                <Typography variant="h6">Interaction history</Typography>
                {selected.interactions.map((item) => (
                  <Card key={item.interactionId} variant="outlined">
                    <CardContent>
                      <Typography variant="body2">
                        <b>Trainee:</b> {item.response || "No response"}
                      </Typography>
                      {item.customerMessage && (
                        <Typography variant="body2" sx={{ mt: 1 }}>
                          <b>Customer:</b> {item.customerMessage}
                        </Typography>
                      )}
                      <Typography
                        variant="body2"
                        sx={{ mt: 1 }}
                        color="text.secondary"
                      >
                        Decision: {label(item.outcome)}
                        {item.retryReason ? ` (${item.retryReason})` : ""}
                      </Typography>
                      {item.assessment && (
                        <Typography variant="body2" sx={{ mt: 1 }}>
                          Score: {item.assessment.overallScore} ·{" "}
                          {item.assessment.evidence
                            .map(
                              (e) =>
                                `${e.measurementId}: ${e.met ? "met" : "not met"}`,
                            )
                            .join(" · ")}
                        </Typography>
                      )}
                    </CardContent>
                  </Card>
                ))}
                {selected.status === "needs_review" && (
                  <Box component="form" onSubmit={review}>
                    <Stack spacing={2}>
                      <Typography variant="h6">Resolve review</Typography>
                      <Select
                        value={decision}
                        onChange={(e) => setDecision(e.target.value)}
                      >
                        <MenuItem value="coaching_required">
                          Coaching required
                        </MenuItem>
                        <MenuItem value="approved">Approve session</MenuItem>
                      </Select>
                      <TextField
                        label="Review notes"
                        multiline
                        minRows={3}
                        value={notes}
                        onChange={(e) => setNotes(e.target.value)}
                      />
                      <Button
                        type="submit"
                        variant="contained"
                        startIcon={<SaveIcon />}
                        disabled={busy}
                      >
                        Record trainer review
                      </Button>
                    </Stack>
                  </Box>
                )}
                {selected.trainerReview && (
                  <Alert severity="success">
                    Reviewed by {selected.trainerReviewerDisplayName ?? "Trainer"}:{" "}
                    {label(selected.trainerReview.decision)}.{" "}
                    {selected.trainerReview.notes}
                  </Alert>
                )}
              </Stack>
            ) : (
              <Typography
                color="text.secondary"
                sx={{ py: 10, textAlign: "center" }}
              >
                Select a session to inspect its interaction history and
                assessment evidence.
              </Typography>
            )}
            <ErrorAlert error={error} />
          </CardContent>
        </Card>
      </Box>
    </Stack>
  );
}

export function ReportsWorkspace() {
  const [report, setReport] = useState<Report>();
  const [error, setError] = useState<string>();
  const [busy, setBusy] = useState(false);
  const refresh = useCallback(async () => {
    setBusy(true);
    try {
      setError(undefined);
      setReport(await api<Report>("/api/reports/overview"));
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : "Unable to load report.",
      );
    } finally {
      setBusy(false);
    }
  }, []);
  useEffect(() => {
    refresh();
  }, [refresh]);
  return (
    <Stack spacing={3}>
      <Stack
        direction={{ xs: "column", sm: "row" }}
        justifyContent="space-between"
        alignItems={{ sm: "center" }}
      >
        <Box>
          <Typography variant="overline" color="primary">
            Reports portal
          </Typography>
          <Typography variant="h4">
            Reporting and competency analytics
          </Typography>
          <Typography color="text.secondary">
            Organisation-scoped session and assessment trends.
          </Typography>
        </Box>
        <Button
          variant="outlined"
          startIcon={<RefreshIcon />}
          onClick={refresh}
          disabled={busy}
        >
          Refresh report
        </Button>
      </Stack>
      {busy && <LinearProgress />}
      <ErrorAlert error={error} />
      {report && (
        <>
          <Box
            sx={{
              display: "grid",
              gridTemplateColumns: {
                xs: "repeat(2, 1fr)",
                md: "repeat(4, 1fr)",
              },
              gap: 2,
            }}
          >
            <Metric label="Total sessions" value={report.totalSessions} />
            <Metric
              label="Completion rate"
              value={percent(report.completionRate)}
            />
            <Metric
              label="Average latest score"
              value={score(report.averageLatestScore)}
            />
            <Metric
              label="Needs review"
              value={report.needsReviewSessions}
              attention
            />
          </Box>
          <Box
            sx={{
              display: "grid",
              gridTemplateColumns: { xs: "1fr", lg: "1fr 1fr" },
              gap: 3,
            }}
          >
            <Card>
              <CardContent>
                <Typography variant="h6" gutterBottom>
                  Competency performance
                </Typography>
                <Typography
                  variant="body2"
                  color="text.secondary"
                  sx={{ mb: 2 }}
                >
                  Met evidence rate
                </Typography>
                <Stack spacing={2}>
                  {report.competencies.length ? (
                    report.competencies.map((item) => (
                      <Box key={item.measurementId}>
                        <Stack direction="row" justifyContent="space-between">
                          <Typography variant="body2">
                            {item.measurementId}
                          </Typography>
                          <Typography variant="body2">
                            {percent(item.metRate)}
                          </Typography>
                        </Stack>
                        <LinearProgress
                          variant="determinate"
                          value={Math.min(100, item.metRate)}
                          sx={{ mt: 0.5, height: 8, borderRadius: 5 }}
                        />
                      </Box>
                    ))
                  ) : (
                    <Typography color="text.secondary">
                      No assessment evidence is available yet.
                    </Typography>
                  )}
                </Stack>
              </CardContent>
            </Card>
            <DataTable
              title="Scenario performance"
              headers={[
                "Scenario",
                "Sessions",
                "Completed",
                "Review",
                "Avg score",
              ]}
              rows={report.scenarios.map((item) => [
                item.scenarioName,
                item.sessionCount,
                `${item.completedCount} (${percent(item.completionRate)})`,
                item.needsReviewCount,
                score(item.averageLatestScore),
              ])}
            />
          </Box>
          <DataTable
            title="Trainee trend summary"
            headers={[
              "Trainee",
              "Sessions",
              "Completed",
              "Needs review",
              "Reviewed",
              "Avg latest score",
            ]}
            rows={report.trainees.map((item) => [
              item.traineeId,
              item.sessionCount,
              item.completedCount,
              item.needsReviewCount,
              item.reviewedCount,
              score(item.averageLatestScore),
            ])}
          />
        </>
      )}
    </Stack>
  );
}
function DataTable({
  title,
  headers,
  rows,
}: {
  title: string;
  headers: string[];
  rows: (string | number)[][];
}) {
  return (
    <Card>
      <CardContent>
        <Typography variant="h6" gutterBottom>
          {title}
        </Typography>
        <TableContainer>
          <Table size="small">
            <TableHead>
              <TableRow>
                {headers.map((header) => (
                  <TableCell key={header}>{header}</TableCell>
                ))}
              </TableRow>
            </TableHead>
            <TableBody>
              {rows.map((row, index) => (
                <TableRow key={index}>
                  {row.map((cell, cellIndex) => (
                    <TableCell key={cellIndex}>{cell}</TableCell>
                  ))}
                </TableRow>
              ))}
              {!rows.length && (
                <EmptyRow
                  colSpan={headers.length}
                  text="No report data is available yet."
                />
              )}
            </TableBody>
          </Table>
        </TableContainer>
      </CardContent>
    </Card>
  );
}

export function AuditWorkspace() {
  const [events, setEvents] = useState<AuditEvent[]>([]);
  const [limit, setLimit] = useState("50");
  const [search, setSearch] = useState("");
  const [page, setPage] = useState(0);
  const [rowsPerPage, setRowsPerPage] = useState(10);
  const [error, setError] = useState<string>();
  const [busy, setBusy] = useState(false);
  const refresh = useCallback(async () => {
    setBusy(true);
    try {
      setError(undefined);
      setEvents(await api<AuditEvent[]>(`/api/audit-events?limit=${limit}`));
      setPage(0);
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : "Unable to load audit events.",
      );
    } finally {
      setBusy(false);
    }
  }, [limit]);
  useEffect(() => {
    refresh();
  }, [refresh]);
  function details(item: AuditEvent) {
    try {
      return item.metadataJson
        ? JSON.stringify(JSON.parse(item.metadataJson))
        : "—";
    } catch {
      return "Recorded metadata";
    }
  }
  const visibleEvents = events.filter((item) => {
    const query = search.trim().toLowerCase();
    if (!query) return true;
    return `${item.actorUserId} ${item.action} ${item.resourceType} ${item.resourceId} ${item.outcome} ${details(item)}`
      .toLowerCase()
      .includes(query);
  });
  return (
    <Stack spacing={3}>
      <Stack
        direction={{ xs: "column", sm: "row" }}
        justifyContent="space-between"
        alignItems={{ sm: "center" }}
      >
        <Box>
          <Typography variant="overline" color="primary">
            Administrator view
          </Typography>
          <Typography variant="h4">Audit log</Typography>
          <Typography color="text.secondary">
            Organisation activity records do not contain trainee response text.
          </Typography>
        </Box>
        <Stack direction="row" spacing={1}>
          <Select
            size="small"
            value={limit}
            onChange={(e) => setLimit(e.target.value)}
          >
            <MenuItem value="25">25 latest</MenuItem>
            <MenuItem value="50">50 latest</MenuItem>
            <MenuItem value="100">100 latest</MenuItem>
          </Select>
          <Button
            variant="outlined"
            startIcon={<RefreshIcon />}
            onClick={refresh}
            disabled={busy}
          >
            Refresh
          </Button>
        </Stack>
      </Stack>
      {busy && <LinearProgress />}
      <ErrorAlert error={error} />
      <Card>
        <CardContent>
          <Stack
            direction={{ xs: "column", md: "row" }}
            justifyContent="space-between"
            spacing={1.5}
            sx={{ mb: 2 }}
          >
            <Box>
              <Typography variant="h6">Recorded events</Typography>
              <Typography variant="body2" color="text.secondary">
                {visibleEvents.length} matching event
                {visibleEvents.length === 1 ? "" : "s"}
              </Typography>
            </Box>
            <TextField
              size="small"
              label="Search audit events"
              value={search}
              onChange={(event) => {
                setSearch(event.target.value);
                setPage(0);
              }}
              placeholder="Actor, action, resource, outcome"
            />
          </Stack>
          <TableContainer>
            <Table size="small">
              <TableHead>
                <TableRow>
                  {[
                    "Time",
                    "Actor",
                    "Action",
                    "Resource",
                    "Outcome",
                    "Details",
                  ].map((header) => (
                    <TableCell key={header}>{header}</TableCell>
                  ))}
                </TableRow>
              </TableHead>
              <TableBody>
                {visibleEvents
                  .slice(page * rowsPerPage, page * rowsPerPage + rowsPerPage)
                  .map((item) => (
                    <TableRow key={item.eventId}>
                      <TableCell>
                        {new Date(item.occurredAtUtc).toLocaleString()}
                      </TableCell>
                      <TableCell>{item.actorDisplayName ?? item.actorUserId}</TableCell>
                      <TableCell>{item.action}</TableCell>
                      <TableCell>
                        {item.resourceType}: {item.resourceId}
                      </TableCell>
                      <TableCell>
                        <Chip
                          size="small"
                          label={item.outcome}
                          color={
                            item.outcome === "success" ? "success" : "warning"
                          }
                        />
                      </TableCell>
                      <TableCell
                        sx={{ maxWidth: 260, wordBreak: "break-word" }}
                      >
                        {details(item)}
                      </TableCell>
                    </TableRow>
                  ))}
                {!visibleEvents.length && (
                  <EmptyRow
                    colSpan={6}
                    text={
                      search
                        ? "No audit events match the search."
                        : "No audit events have been recorded for this organisation yet."
                    }
                  />
                )}
              </TableBody>
            </Table>
          </TableContainer>
          <TablePagination
            component="div"
            count={visibleEvents.length}
            page={page}
            onPageChange={(_, nextPage) => setPage(nextPage)}
            rowsPerPage={rowsPerPage}
            onRowsPerPageChange={(event) => {
              setRowsPerPage(Number(event.target.value));
              setPage(0);
            }}
            rowsPerPageOptions={[10, 25, 50]}
          />
        </CardContent>
      </Card>
    </Stack>
  );
}

export function OrganisationWorkspace() {
  const { showToast } = useToast();
  const [members, setMembers] = useState<Member[]>([]);
  const [capabilities, setCapabilities] = useState<OrganizationAiCapabilities>();
  const [organization, setOrganization] = useState<OrganizationProfile>();
  const [organizationName, setOrganizationName] = useState("");
  const [contactEmail, setContactEmail] = useState("");
  const [contactPhone, setContactPhone] = useState("");
  const [plan, setPlan] = useState<OrganizationAiCapabilities["plan"]>("Pro");
  const [pendingPlan, setPendingPlan] = useState<OrganizationAiCapabilities["plan"]>();
  const [memberPage, setMemberPage] = useState(0);
  const [membersPerPage, setMembersPerPage] = useState(10);
  const [organizationTab, setOrganizationTab] = useState(0);
  const [selected, setSelected] = useState<Member>();
  const [screen, setScreen] = useState<"list" | "new" | "manage">("list");
  const [error, setError] = useState<string>();
  const [notice, setNotice] = useState<string>();
  const [busy, setBusy] = useState(false);
  const [form, setForm] = useState({
    externalSubjectId: "",
    localUsername: "",
    localPassword: "",
    displayName: "",
    email: "",
    roles: ["Trainee"] as string[],
  });
  const [editRoles, setEditRoles] = useState<string[]>([]);
  const [editStatus, setEditStatus] = useState("active");
  const [editDisplayName, setEditDisplayName] = useState("");
  const [editEmail, setEditEmail] = useState("");
  const [password, setPassword] = useState("");
  const [username, setUsername] = useState("");
  const refresh = useCallback(async () => {
    try {
      const [nextMembers, nextCapabilities, context] = await Promise.all([
        api<Member[]>("/api/organization/members"),
        api<OrganizationAiCapabilities>("/api/organization/ai-capabilities"),
        api<{ organization: OrganizationProfile }>("/api/app/context"),
      ]);
      setMembers(nextMembers);
      setCapabilities(nextCapabilities);
      setPlan(nextCapabilities.plan);
      setOrganization(context.organization);
      setOrganizationName(context.organization.name);
      setContactEmail(context.organization.contactEmail ?? "");
      setContactPhone(context.organization.contactPhone ?? "");
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : "Unable to load members.",
      );
    }
  }, []);
  useEffect(() => {
    refresh();
  }, [refresh]);
  async function savePlan(nextPlan = plan) {
    setBusy(true);
    try {
      const updated = await api<OrganizationAiCapabilities>("/api/organization/plan", {
        method: "PUT",
        body: JSON.stringify({ plan: nextPlan }),
      });
      setCapabilities(updated);
      setPlan(updated.plan);
      setPendingPlan(undefined);
      setNotice(`Organisation plan updated to ${updated.plan}.`);
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : "Unable to update organisation plan.");
    } finally {
      setBusy(false);
    }
  }
  async function saveOrganizationProfile() {
    setBusy(true);
    try {
      const updated = await api<OrganizationProfile>("/api/organization/profile", {
        method: "PUT",
        body: JSON.stringify({ name: organizationName, contactEmail: contactEmail || null, contactPhone: contactPhone || null }),
      });
      setOrganization(updated);
      setOrganizationName(updated.name);
      setContactEmail(updated.contactEmail ?? "");
      setContactPhone(updated.contactPhone ?? "");
      setNotice("Organisation details updated.");
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : "Unable to update organisation details.");
    } finally {
      setBusy(false);
    }
  }
  useEffect(() => {
    if (notice) showToast(notice);
  }, [notice, showToast]);
  const toggle = (
    role: string,
    selectedRoles: string[],
    setter: (items: string[]) => void,
  ) =>
    setter(
      selectedRoles.includes(role)
        ? selectedRoles.filter((item) => item !== role)
        : [...selectedRoles, role],
    );
  function manage(member: Member) {
    setSelected(member);
    setEditRoles(member.membership.roles);
    setEditStatus(member.membership.status);
    setEditDisplayName(member.user.displayName);
    setEditEmail(member.user.email);
    setUsername(member.localCredential?.username ?? "");
    setPassword("");
    setScreen("manage");
  }
  async function create(event: FormEvent) {
    event.preventDefault();
    setBusy(true);
    setError(undefined);
    try {
      await api<Member>("/api/organization/members", {
        method: "POST",
        body: JSON.stringify(form),
      });
      setForm({
        externalSubjectId: "",
        localUsername: "",
        localPassword: "",
        displayName: "",
        email: "",
        roles: ["Trainee"],
      });
      setNotice("Member created.");
      await refresh();
      setScreen("list");
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : "Unable to create member.",
      );
    } finally {
      setBusy(false);
    }
  }
  async function saveAccess() {
    if (!selected) return;
    setBusy(true);
    try {
      await api(
        `/api/organization/memberships/${encodeURIComponent(selected.membership.membershipId)}`,
        {
          method: "PUT",
          body: JSON.stringify({ roles: editRoles, status: editStatus }),
        },
      );
      setNotice("Member access updated.");
      setScreen("list");
      await refresh();
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : "Unable to update member.",
      );
    } finally {
      setBusy(false);
    }
  }
  async function saveProfile() {
    if (!selected) return;
    setBusy(true);
    setError(undefined);
    try {
      const updated = await api<Member>(
        `/api/organization/memberships/${encodeURIComponent(selected.membership.membershipId)}/profile`,
        {
          method: "PUT",
          body: JSON.stringify({
            displayName: editDisplayName,
            email: editEmail,
          }),
        },
      );
      setSelected(updated);
      setNotice("Member profile updated.");
      await refresh();
    } catch (cause) {
      setError(
        cause instanceof Error
          ? cause.message
          : "Unable to update member profile.",
      );
    } finally {
      setBusy(false);
    }
  }
  async function savePassword() {
    if (!selected || password.length < 12) {
      setError("Use a password with at least 12 characters.");
      return;
    }
    setBusy(true);
    try {
      const result = await api<{ username: string }>(
        `/api/organization/memberships/${encodeURIComponent(selected.membership.membershipId)}/local-password`,
        {
          method: "PUT",
          body: JSON.stringify({ username: username || null, password }),
        },
      );
      setPassword("");
      setUsername(result.username);
      setNotice(`Password updated for ${result.username}.`);
      await refresh();
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : "Unable to update password.",
      );
    } finally {
      setBusy(false);
    }
  }
  if (screen === "manage" && selected) {
    return (
      <Stack spacing={3}>
        <Stack
          direction="row"
          justifyContent="space-between"
          alignItems="center"
        >
          <Box>
            <Typography variant="overline" color="primary">
              Administrator view
            </Typography>
            <Typography variant="h4">Manage member</Typography>
            <Typography color="text.secondary">
              {selected.user.displayName} · {selected.user.email}
            </Typography>
          </Box>
          <Button onClick={() => setScreen("list")}>Back to members</Button>
        </Stack>
        <ErrorAlert error={error} />
        <Card>
          <CardContent>
            <Stack spacing={2}>
              <Typography variant="h6">Member profile</Typography>
              <TextField
                label="Subject ID"
                value={selected.user.externalSubjectId}
                slotProps={{ htmlInput: { readOnly: true } }}
                helperText="Identity-provider subject; this cannot be changed here."
              />
              <TextField
                label="Display name"
                value={editDisplayName}
                onChange={(e) => setEditDisplayName(e.target.value)}
                required
              />
              <TextField
                label="Email"
                type="email"
                value={editEmail}
                onChange={(e) => setEditEmail(e.target.value)}
                required
              />
              <Button
                variant="contained"
                onClick={saveProfile}
                disabled={busy || !editDisplayName.trim() || !editEmail.trim()}
              >
                Save profile
              </Button>
            </Stack>
          </CardContent>
        </Card>
        <Card>
          <CardContent>
            <Stack spacing={2}>
              <Typography variant="h6">Access and status</Typography>
              <RoleSelector
                selected={editRoles}
                toggle={(role) => toggle(role, editRoles, setEditRoles)}
              />
              <FormControl>
                <InputLabel id="member-status-label">Status</InputLabel>
                <Select
                  labelId="member-status-label"
                  label="Status"
                  value={editStatus}
                  onChange={(e) => setEditStatus(e.target.value)}
                >
                  <MenuItem value="active">Active</MenuItem>
                  <MenuItem value="suspended">Inactive</MenuItem>
                </Select>
              </FormControl>
              <Typography variant="body2" color="text.secondary">
                Inactive members cannot sign in to this organisation.
              </Typography>
              <Button
                variant="contained"
                onClick={saveAccess}
                disabled={busy || !editRoles.length}
              >
                Save access
              </Button>
              <Divider />
              <Typography variant="h6">Local password sign-in</Typography>
              <TextField
                label="Local username"
                value={username}
                onChange={(e) => setUsername(e.target.value)}
                autoComplete="off"
              />
              <TextField
                label="New password"
                type="password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                helperText="Leave blank unless you want to set or reset the password. At least 12 characters."
                autoComplete="new-password"
              />
              <Button
                variant="outlined"
                onClick={savePassword}
                disabled={busy || password.length < 12}
              >
                Set or reset password
              </Button>
            </Stack>
          </CardContent>
        </Card>
      </Stack>
    );
  }
  return (
    <Stack spacing={3}>
      <Box>
        <Typography variant="overline" color="primary">
          Administrator view
        </Typography>
        <Typography variant="h4">
          {screen === "new" ? "Add new member" : "Organisation"}
        </Typography>
        <Typography color="text.secondary">
          Manage organisation details, plan, AI availability, and members.
        </Typography>
      </Box>
      <ErrorAlert error={error} />
      {notice && (
        <Alert severity="success" onClose={() => setNotice(undefined)}>
          {notice}
        </Alert>
      )}
      <Dialog open={Boolean(pendingPlan)} onClose={() => setPendingPlan(undefined)}>
        <DialogTitle>Change organisation plan?</DialogTitle>
        <DialogContent>
          <Typography>
            Change this organisation from {plan} to {pendingPlan}? This updates
            the AI capabilities available to the organisation.
          </Typography>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setPendingPlan(undefined)}>Cancel</Button>
          <Button
            variant="contained"
            onClick={() => pendingPlan && savePlan(pendingPlan)}
            disabled={busy}
          >
            Change plan
          </Button>
        </DialogActions>
      </Dialog>
      {screen === "list" && (
        <Tabs value={organizationTab} onChange={(_, value) => setOrganizationTab(value)}>
          <Tab label="Organisation details" />
          <Tab label={`Members (${members.length})`} />
        </Tabs>
      )}
      {screen === "list" && organizationTab === 0 && (
        <Box
          sx={{
            display: "grid",
            gridTemplateColumns: { xs: "1fr", lg: "minmax(0, 1fr) minmax(0, 1fr)" },
            gap: 2,
          }}
        >
        <Card>
          <CardContent>
            <Stack spacing={2}>
              <Typography variant="h6">Organisation details</Typography>
              <TextField label="Organisation ID" value={organization?.organizationId ?? "Loading…"} disabled />
              <TextField label="Organisation name" required value={organizationName} onChange={(event) => setOrganizationName(event.target.value)} />
              <TextField label="Contact email" type="email" value={contactEmail} onChange={(event) => setContactEmail(event.target.value)} />
              <TextField label="Contact phone" value={contactPhone} onChange={(event) => setContactPhone(event.target.value)} />
              <Button variant="contained" onClick={saveOrganizationProfile} disabled={busy || !organizationName.trim()}>
                Save organisation details
              </Button>
            </Stack>
          </CardContent>
        </Card>
      <Card>
        <CardContent>
          <Stack spacing={2}>
            <Typography variant="h6">Organisation plan and AI</Typography>
            <FormControl>
              <Typography variant="subtitle2">Plan</Typography>
              <RadioGroup
                value={plan}
                onChange={(event) =>
                  setPendingPlan(
                    event.target.value as OrganizationAiCapabilities["plan"],
                  )
                }
              >
                <FormControlLabel value="Basic" control={<Radio />} label={<Box><Typography>Basic</Typography><Typography variant="caption" color="text.secondary">Manual scenario design and deterministic training support.</Typography></Box>} />
                <FormControlLabel value="Pro" control={<Radio />} label={<Box><Typography>Pro</Typography><Typography variant="caption" color="text.secondary">AI-assisted scenario creation, customer simulation, assessment and reports.</Typography></Box>} />
                <FormControlLabel value="Enterprise" control={<Radio />} label={<Box><Typography>Enterprise</Typography><Typography variant="caption" color="text.secondary">Pro capabilities with governance, configurable allowances and model policy.</Typography></Box>} />
              </RadioGroup>
            </FormControl>
            <Typography variant="body2" color="text.secondary">
              {capabilities?.platformOpenAiEnabled
                ? "AI availability is controlled by this plan and enforced by the server."
                : "OpenAI is not enabled for this platform environment."}
            </Typography>
            <Stack direction="row" spacing={1} sx={{ flexWrap: "wrap" }}>
              <Chip size="small" color={capabilities?.aiScenarioGeneration ? "success" : "default"} label="AI scenario generation" />
              <Chip size="small" color={capabilities?.aiCustomerSimulation ? "success" : "default"} label="AI customer simulation" />
              <Chip size="small" color={capabilities?.aiInteractionAssessment ? "success" : "default"} label="AI assessment" />
              <Chip size="small" color={capabilities?.aiCompletedSessionReports ? "success" : "default"} label="AI session reports" />
            </Stack>
          </Stack>
        </CardContent>
      </Card>
        </Box>
      )}
      {screen === "list" && organizationTab === 1 && (
        <Stack direction="row" justifyContent="flex-end">
          <Button
            variant="contained"
            startIcon={<AddOutlinedIcon />}
            onClick={() => setScreen("new")}
          >
            Add new member
          </Button>
        </Stack>
      )}
      {screen === "new" && (
        <>
          <Button sx={{ alignSelf: "start" }} onClick={() => setScreen("list")}>
            Back to members
          </Button>
          <Card>
            <CardContent>
              <Typography variant="h6" gutterBottom>
                Add member
              </Typography>
              <Box component="form" onSubmit={create} autoComplete="off">
                <Stack spacing={2}>
                  <Box
                    sx={{
                      display: "grid",
                      gridTemplateColumns: { xs: "1fr", md: "1fr 1fr" },
                      gap: 2,
                    }}
                  >
                    <TextField
                      label="External subject ID"
                      value={form.externalSubjectId}
                      onChange={(e) =>
                        setForm({ ...form, externalSubjectId: e.target.value })
                      }
                      helperText="Optional for a local user"
                      autoComplete="off"
                    />
                    <TextField
                      label="Local username"
                      value={form.localUsername}
                      onChange={(e) =>
                        setForm({ ...form, localUsername: e.target.value })
                      }
                      helperText="Required if there is no external subject ID"
                      autoComplete="off"
                    />
                    <TextField
                      label="Initial local password"
                      type="password"
                      value={form.localPassword}
                      onChange={(e) =>
                        setForm({ ...form, localPassword: e.target.value })
                      }
                      helperText="Required with local username; 12+ characters"
                      autoComplete="new-password"
                    />
                    <Box />
                    <TextField
                      label="Display name"
                      required
                      value={form.displayName}
                      onChange={(e) =>
                        setForm({ ...form, displayName: e.target.value })
                      }
                    />
                    <TextField
                      label="Email"
                      type="email"
                      required
                      value={form.email}
                      onChange={(e) =>
                        setForm({ ...form, email: e.target.value })
                      }
                    />
                  </Box>
                  <RoleSelector
                    selected={form.roles}
                    toggle={(role) =>
                      toggle(role, form.roles, (value) =>
                        setForm({ ...form, roles: value }),
                      )
                    }
                  />
                  <Button
                    type="submit"
                    variant="contained"
                    disabled={busy || !form.roles.length}
                  >
                    Create member
                  </Button>
                </Stack>
              </Box>
            </CardContent>
          </Card>
        </>
      )}
      {screen === "list" && organizationTab === 1 && (
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Current members
            </Typography>
            <TableContainer>
              <Table size="small">
                <TableHead>
                  <TableRow>
                    {[
                      "Name",
                      "Email",
                      "External subject",
                      "Roles",
                      "Status",
                      "",
                    ].map((header) => (
                      <TableCell key={header}>{header}</TableCell>
                    ))}
                  </TableRow>
                </TableHead>
                <TableBody>
                  {members
                    .slice(memberPage * membersPerPage, memberPage * membersPerPage + membersPerPage)
                    .map((item) => (
                    <TableRow key={item.membership.membershipId}>
                      <TableCell>{item.user.displayName}</TableCell>
                      <TableCell>{item.user.email}</TableCell>
                      <TableCell>{item.user.externalSubjectId}</TableCell>
                      <TableCell>{item.membership.roles.join(", ")}</TableCell>
                      <TableCell>
                        <Chip
                          size="small"
                          label={
                            item.membership.status === "active"
                              ? "Active"
                              : "Inactive"
                          }
                          color={
                            item.membership.status === "active"
                              ? "success"
                              : "default"
                          }
                        />
                      </TableCell>
                      <TableCell>
                        <Button size="small" onClick={() => manage(item)}>
                          Manage
                        </Button>
                      </TableCell>
                    </TableRow>
                    ))}
                  {!members.length && (
                    <EmptyRow
                      colSpan={6}
                      text="No members have been created yet."
                    />
                  )}
                </TableBody>
              </Table>
            </TableContainer>
          </CardContent>
        </Card>
      )}
    </Stack>
  );
}

function LegacyOrganizationWorkspace() {
  const [members, setMembers] = useState<Member[]>([]);
  const [memberPage, setMemberPage] = useState(0);
  const [membersPerPage, setMembersPerPage] = useState(10);
  const [selected, setSelected] = useState<Member>();
  const [dialogOpen, setDialogOpen] = useState(false);
  const [error, setError] = useState<string>();
  const [notice, setNotice] = useState<string>();
  const [busy, setBusy] = useState(false);
  const [form, setForm] = useState({
    externalSubjectId: "",
    localUsername: "",
    localPassword: "",
    displayName: "",
    email: "",
    roles: ["Trainee"] as string[],
  });
  const [editRoles, setEditRoles] = useState<string[]>([]);
  const [editStatus, setEditStatus] = useState("active");
  const [password, setPassword] = useState("");
  const [username, setUsername] = useState("");
  const refresh = useCallback(async () => {
    try {
      setMembers(await api<Member[]>("/api/organization/members"));
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : "Unable to load members.",
      );
    }
  }, []);
  useEffect(() => {
    refresh();
  }, [refresh]);
  const toggle = (
    role: string,
    selectedRoles: string[],
    setter: (items: string[]) => void,
  ) =>
    setter(
      selectedRoles.includes(role)
        ? selectedRoles.filter((item) => item !== role)
        : [...selectedRoles, role],
    );
  async function create(event: FormEvent) {
    event.preventDefault();
    setBusy(true);
    setError(undefined);
    try {
      await api<Member>("/api/organization/members", {
        method: "POST",
        body: JSON.stringify(form),
      });
      setForm({
        externalSubjectId: "",
        localUsername: "",
        localPassword: "",
        displayName: "",
        email: "",
        roles: ["Trainee"],
      });
      setNotice("Member created.");
      await refresh();
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : "Unable to create member.",
      );
    } finally {
      setBusy(false);
    }
  }
  function manage(member: Member) {
    setSelected(member);
    setEditRoles(member.membership.roles);
    setEditStatus(member.membership.status);
    setPassword("");
    setUsername(member.localCredential?.username ?? "");
    setDialogOpen(true);
  }
  async function saveAccess() {
    if (!selected) return;
    setBusy(true);
    try {
      await api(
        `/api/organization/memberships/${encodeURIComponent(selected.membership.membershipId)}`,
        {
          method: "PUT",
          body: JSON.stringify({ roles: editRoles, status: editStatus }),
        },
      );
      setNotice("Member access updated.");
      setDialogOpen(false);
      await refresh();
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : "Unable to update member.",
      );
    } finally {
      setBusy(false);
    }
  }
  async function savePassword() {
    if (!selected || password.length < 12) {
      setError("Use a password with at least 12 characters.");
      return;
    }
    setBusy(true);
    try {
      const result = await api<{ username: string }>(
        `/api/organization/memberships/${encodeURIComponent(selected.membership.membershipId)}/local-password`,
        {
          method: "PUT",
          body: JSON.stringify({ username: username || null, password }),
        },
      );
      setPassword("");
      setNotice(`Password updated for ${result.username}.`);
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : "Unable to update password.",
      );
    } finally {
      setBusy(false);
    }
  }
  return (
    <Stack spacing={3}>
      <Box>
        <Typography variant="overline" color="primary">
          Administrator view
        </Typography>
        <Typography variant="h4">Organisation members</Typography>
        <Typography color="text.secondary">
          Create members, assign platform roles, and manage local-password
          sign-in.
        </Typography>
      </Box>
      <ErrorAlert error={error} />
      {notice && (
        <Alert severity="success" onClose={() => setNotice(undefined)}>
          {notice}
        </Alert>
      )}
      <Card>
        <CardContent>
          <Typography variant="h6" gutterBottom>
            Add member
          </Typography>
          <Box component="form" onSubmit={create}>
            <Stack spacing={2}>
              <Box
                sx={{
                  display: "grid",
                  gridTemplateColumns: { xs: "1fr", md: "1fr 1fr" },
                  gap: 2,
                }}
              >
                <TextField
                  label="External subject ID"
                  value={form.externalSubjectId}
                  onChange={(e) =>
                    setForm({ ...form, externalSubjectId: e.target.value })
                  }
                  helperText="Optional for a local user"
                />
                <TextField
                  label="Local username"
                  value={form.localUsername}
                  onChange={(e) =>
                    setForm({ ...form, localUsername: e.target.value })
                  }
                  helperText="Required if there is no external subject ID"
                />
                <TextField
                  label="Initial local password"
                  type="password"
                  value={form.localPassword}
                  onChange={(e) =>
                    setForm({ ...form, localPassword: e.target.value })
                  }
                  helperText="Required with local username; 12+ characters"
                />
                <Box />
                <TextField
                  label="Display name"
                  required
                  value={form.displayName}
                  onChange={(e) =>
                    setForm({ ...form, displayName: e.target.value })
                  }
                />
                <TextField
                  label="Email"
                  type="email"
                  required
                  value={form.email}
                  onChange={(e) => setForm({ ...form, email: e.target.value })}
                />
              </Box>
              <RoleSelector
                selected={form.roles}
                toggle={(role) =>
                  toggle(role, form.roles, (value) =>
                    setForm({ ...form, roles: value }),
                  )
                }
              />
              <Button
                type="submit"
                variant="contained"
                disabled={busy || !form.roles.length}
              >
                Create member
              </Button>
            </Stack>
          </Box>
        </CardContent>
      </Card>
      <Card>
        <CardContent>
          <Typography variant="h6" gutterBottom>
            Current members
          </Typography>
          <TableContainer>
            <Table size="small">
              <TableHead>
                <TableRow>
                  {[
                    "Name",
                    "Email",
                    "External subject",
                    "Roles",
                    "Status",
                    "",
                  ].map((header) => (
                    <TableCell key={header}>{header}</TableCell>
                  ))}
                </TableRow>
              </TableHead>
              <TableBody>
                {members
                  .slice(memberPage * membersPerPage, memberPage * membersPerPage + membersPerPage)
                  .map((item) => (
                  <TableRow key={item.membership.membershipId}>
                    <TableCell>{item.user.displayName}</TableCell>
                    <TableCell>{item.user.email}</TableCell>
                    <TableCell>{item.user.externalSubjectId}</TableCell>
                    <TableCell>{item.membership.roles.join(", ")}</TableCell>
                    <TableCell>
                      <Chip
                        size="small"
                        label={item.membership.status}
                        color={
                          item.membership.status === "active"
                            ? "success"
                            : "default"
                        }
                      />
                    </TableCell>
                    <TableCell>
                      <Button size="small" onClick={() => manage(item)}>
                        Manage
                      </Button>
                    </TableCell>
                  </TableRow>
                  ))}
                {!members.length && (
                  <EmptyRow
                    colSpan={6}
                    text="No members have been created yet."
                  />
                )}
              </TableBody>
            </Table>
          </TableContainer>
          <TablePagination
            component="div"
            count={members.length}
            page={memberPage}
            onPageChange={(_, nextPage) => setMemberPage(nextPage)}
            rowsPerPage={membersPerPage}
            onRowsPerPageChange={(event) => {
              setMembersPerPage(Number(event.target.value));
              setMemberPage(0);
            }}
            rowsPerPageOptions={[5, 10, 25]}
          />
        </CardContent>
      </Card>
      <Dialog
        open={dialogOpen}
        onClose={() => setDialogOpen(false)}
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>Manage {selected?.user.displayName}</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1 }}>
            <Typography variant="body2" color="text.secondary">
              {selected?.user.email}
            </Typography>
            <RoleSelector
              selected={editRoles}
              toggle={(role) => toggle(role, editRoles, setEditRoles)}
            />
            <Select
              value={editStatus}
              onChange={(e) => setEditStatus(e.target.value)}
            >
              <MenuItem value="active">Active</MenuItem>
              <MenuItem value="suspended">Suspended</MenuItem>
            </Select>
            <Divider />
            <Typography variant="h6">Local password sign-in</Typography>
            <Typography variant="body2" color="text.secondary">
              Set a new password without revealing the current password. A
              username is only required when enabling local sign-in for the
              first time.
            </Typography>
            <TextField
              label="Local username"
              value={username}
              onChange={(e) => setUsername(e.target.value)}
            />
            <TextField
              label="New password"
              type="password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              helperText="At least 12 characters"
            />
            <Button variant="outlined" onClick={savePassword} disabled={busy}>
              Set or reset password
            </Button>
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setDialogOpen(false)}>Cancel</Button>
          <Button
            variant="contained"
            onClick={saveAccess}
            disabled={busy || !editRoles.length}
          >
            Save access
          </Button>
        </DialogActions>
      </Dialog>
    </Stack>
  );
}
function RoleSelector({
  selected,
  toggle,
}: {
  selected: string[];
  toggle: (role: string) => void;
}) {
  return (
    <Box>
      <Typography variant="subtitle2">Platform roles</Typography>
      <FormGroup row>
        {roles.map((role) => (
          <FormControlLabel
            key={role}
            label={role}
            control={
              <Checkbox
                checked={selected.includes(role)}
                onChange={() => toggle(role)}
              />
            }
          />
        ))}
      </FormGroup>
    </Box>
  );
}
