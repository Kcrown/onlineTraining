using System.Collections.Concurrent;
using System.Text.Json.Nodes;

namespace ScenarioValidation.Api.Services;

public sealed record StartTrainingRequest(string ScenarioId, string ScenarioVersion, string TraineeId);
public sealed record SubmitTrainingResponse(string Response);
public sealed record AssessmentEvidence(string MeasurementId, bool Met, string? Excerpt, int? ScoreOutOfTen = null);
public sealed record CriticalRuleCheck(string RuleId, bool Passed, string Message);
public sealed record AssessmentResult(int OverallScore, IReadOnlyList<AssessmentEvidence> Evidence, IReadOnlyList<CriticalRuleCheck> CriticalRuleChecks, string Feedback);
public sealed record LearningGap(string StateId, int StateAttempts, IReadOnlyList<int> Scores, IReadOnlyList<AssessmentEvidence> UnmetEvidence, string AssessmentFeedback, DateTimeOffset RecordedAtUtc);
public sealed record TrainerReview(string ReviewerId, string Decision, string? Notes, DateTimeOffset ReviewedAtUtc);
public sealed record ReviewTrainingRequest(string ReviewerId, string Decision, string? Notes);
public sealed record TrainingSessionSummary(string SessionId, string TraineeId, string CurrentStateId, int Attempt, string Status, int? LatestScore, string? Feedback, DateTimeOffset? StartedAtUtc, DateTimeOffset? CompletedAtUtc, DateTimeOffset? LastActivityAtUtc, TrainerReview? TrainerReview, string? TraineeDisplayName = null, string? OrganizationName = null, string? ScenarioId = null, string? ScenarioName = null, string? ScenarioVersion = null);
public enum ReviewResultStatus { Recorded, NotFound, NotPendingReview, InvalidRequest }
public sealed record ReviewResult(ReviewResultStatus Status, TrainingSessionView? Session, string? Message);
public sealed record TrainingInteraction(
    string InteractionId,
    DateTimeOffset SubmittedAtUtc,
    string StateId,
    int Attempt,
    string Response,
    AssessmentResult? Assessment,
    string Outcome,
    string? NextStateId,
    string? RetryReason,
    string? CustomerMessage = null);
public sealed record TrainingSessionView(
    string SessionId,
    string TraineeId,
    string OrganizationId,
    string CurrentStateId,
    int Attempt,
    string Status,
    int? LatestScore,
    string? Feedback,
    AssessmentResult? LatestAssessment,
    IReadOnlyList<TrainingInteraction> Interactions,
    string? CustomerMessage,
    TrainerReview? TrainerReview,
    DateTimeOffset? StartedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    string? TraineeDisplayName = null,
    string? OrganizationName = null,
    string? TrainerReviewerDisplayName = null,
    CompletedSessionReport? CompletedReport = null,
    IReadOnlyList<LearningGap>? LearningGaps = null,
    string? ScenarioId = null,
    string? ScenarioName = null,
    string? ScenarioVersion = null);
public sealed record TraineeScenarioAttempt(
    string ScenarioId,
    string ScenarioName,
    string ScenarioVersion,
    TrainingSessionView Session);

public interface IResponseAssessor
{
    Task<AssessmentResult> AssessAsync(JsonObject state, string response, CancellationToken cancellationToken = default);
}

public static class AssessmentScoring
{
    public static int CalculateOverallScore(JsonObject state, IReadOnlyList<AssessmentEvidence> evidence)
    {
        var configuredMeasures = state["evaluation"]?["measurements"]?.AsArray().OfType<JsonObject>().ToList() ?? [];
        if (configuredMeasures.Count == 0) return 0;

        var evidenceByMeasure = evidence.ToDictionary(item => item.MeasurementId, StringComparer.Ordinal);
        var totalWeight = configuredMeasures.Sum(item => Math.Max(0, item["weight"]?.GetValue<int?>() ?? 0));

        if (totalWeight == 0)
        {
            var average = evidence.Count == 0
                ? 0
                : evidence.Average(item => ScoreOutOfTen(item) * 10m);
            return (int)Math.Round(average, MidpointRounding.AwayFromZero);
        }

        var weightedScore = configuredMeasures.Sum(measure =>
        {
            var measurementId = measure["measurementId"]?.GetValue<string>() ?? string.Empty;
            var weight = Math.Max(0, measure["weight"]?.GetValue<int?>() ?? 0);
            return evidenceByMeasure.TryGetValue(measurementId, out var item)
                ? ScoreOutOfTen(item) * 10m * weight
                : 0;
        });

        return (int)Math.Round(weightedScore / totalWeight, MidpointRounding.AwayFromZero);
    }

    public static int ScoreOutOfTen(AssessmentEvidence evidence) =>
        Math.Clamp(evidence.ScoreOutOfTen ?? (evidence.Met ? 10 : 0), 0, 10);
}

public interface ICustomerDialogueGenerator
{
    Task<string> GenerateAsync(JsonObject state, int attempt, string? retryReason, string? priorTraineeResponse, CancellationToken cancellationToken = default);
}

public sealed class TrainingRuntime
{
    private readonly ScenarioPublisher _publisher;
    private readonly IResponseAssessor _assessor;
    private readonly ICustomerDialogueGenerator _customerDialogue;
    private readonly ITrainingSessionStore _store;
    private readonly ConcurrentDictionary<string, Session> _sessions = new();

    public TrainingRuntime(ScenarioPublisher publisher, IResponseAssessor assessor, ICustomerDialogueGenerator customerDialogue, ITrainingSessionStore store)
    {
        _publisher = publisher;
        _assessor = assessor;
        _customerDialogue = customerDialogue;
        _store = store;
    }

    public async Task<TrainingSessionView?> StartAsync(StartTrainingRequest request, string organizationId = "ORG_DEMO", CancellationToken cancellationToken = default)
    {
        var definition = await _publisher.GetPublishedAsync(request.ScenarioId, request.ScenarioVersion, cancellationToken) as JsonObject;
        if (definition is null) return null;
        var startState = definition["scenario"]?["startStateId"]?.GetValue<string>();
        if (string.IsNullOrWhiteSpace(startState)) return null;
        var state = FindState(definition, startState);
        if (state is null) return null;

        var session = new Session(Guid.NewGuid().ToString("N"), request.TraineeId, organizationId, definition, startState, 1, DateTimeOffset.UtcNow);
        session.CustomerMessage = await _customerDialogue.GenerateAsync(state, session.Attempt, null, null, cancellationToken);
        _sessions[session.Id] = session;
        await _store.SaveAsync(session.ToPersisted(), cancellationToken);
        return session.ToView();
    }

    public async Task<TrainingSessionView?> GetAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var session = await GetSessionAsync(sessionId, cancellationToken);
        return session?.ToView();
    }

    public async Task<CompletedSessionReport?> GetCompletedReportAsync(
        string sessionId,
        ICompletedSessionReportGenerator generator,
        bool regenerate = false,
        CancellationToken cancellationToken = default)
    {
        var session = await GetSessionAsync(sessionId, cancellationToken);
        if (session is null || !IsCompletionStatus(session.Status)) return null;
        if (!regenerate && session.CompletedReport is not null) return session.CompletedReport;

        var report = await generator.GenerateAsync(session.ToView(), cancellationToken);
        session.CompletedReport = report;
        await _store.SaveAsync(session.ToPersisted(), cancellationToken);
        return report;
    }

    public async Task<TrainingSessionView?> GetLatestActiveForTraineeAsync(string traineeId, string organizationId, CancellationToken cancellationToken = default)
    {
        var sessions = await _store.ListAsync(cancellationToken);
        var session = sessions
            .Where(item => item.TraineeId == traineeId && item.OrganizationId == organizationId && item.Status == "active")
            .OrderByDescending(item => item.Interactions?.OrderByDescending(interaction => interaction.SubmittedAtUtc).FirstOrDefault()?.SubmittedAtUtc ?? item.StartedAtUtc ?? DateTimeOffset.MinValue)
            .FirstOrDefault();
        return session is null ? null : (await GetSessionAsync(session.SessionId, cancellationToken))?.ToView();
    }

    public async Task<IReadOnlyList<TraineeScenarioAttempt>> ListForTraineeAsync(string traineeId, string organizationId, CancellationToken cancellationToken = default)
    {
        var sessions = await _store.ListAsync(cancellationToken);
        var matching = sessions
            .Where(session => session.TraineeId == traineeId && session.OrganizationId == organizationId)
            .OrderByDescending(session => session.CompletedAtUtc ?? session.StartedAtUtc ?? DateTimeOffset.MinValue)
            .ToList();
        var views = new List<TraineeScenarioAttempt>();
        foreach (var session in matching)
        {
            var loaded = await GetSessionAsync(session.SessionId, cancellationToken);
            if (loaded is null) continue;
            var scenario = loaded.Definition["scenario"] as JsonObject;
            var scenarioId = scenario?["id"]?.GetValue<string>();
            var version = scenario?["version"]?.GetValue<string>();
            if (string.IsNullOrWhiteSpace(scenarioId) || string.IsNullOrWhiteSpace(version)) continue;
            views.Add(new TraineeScenarioAttempt(
                scenarioId,
                scenario?["name"]?.GetValue<string>() ?? scenarioId,
                version,
                loaded.ToView()));
        }
        return views;
    }

    public async Task<IReadOnlyList<TrainingSessionSummary>> ListAsync(string? status = null, string? organizationId = null, CancellationToken cancellationToken = default)
    {
        var sessions = await _store.ListAsync(cancellationToken);
        return sessions
            .Where(session => string.IsNullOrWhiteSpace(status) || string.Equals(session.Status, status, StringComparison.OrdinalIgnoreCase))
            .Where(session => string.IsNullOrWhiteSpace(organizationId) || string.Equals(session.OrganizationId, organizationId, StringComparison.Ordinal))
            .Select(session =>
            {
                var scenario = session.Definition["scenario"] as JsonObject;
                return new TrainingSessionSummary(
                    session.SessionId,
                    session.TraineeId,
                    session.CurrentStateId,
                    session.Attempt,
                    session.Status,
                    session.LatestScore,
                    session.Feedback,
                    session.StartedAtUtc ?? session.Interactions?.OrderBy(item => item.SubmittedAtUtc).FirstOrDefault()?.SubmittedAtUtc ?? session.TrainerReview?.ReviewedAtUtc,
                    session.CompletedAtUtc ?? (IsCompletionStatus(session.Status) ? session.Interactions?.OrderBy(item => item.SubmittedAtUtc).LastOrDefault()?.SubmittedAtUtc : session.Status == "reviewed" ? session.TrainerReview?.ReviewedAtUtc : null),
                    session.Interactions?.OrderBy(item => item.SubmittedAtUtc).LastOrDefault()?.SubmittedAtUtc ?? session.TrainerReview?.ReviewedAtUtc ?? session.StartedAtUtc,
                    session.TrainerReview,
                    ScenarioId: scenario?["id"]?.GetValue<string>(),
                    ScenarioName: scenario?["name"]?.GetValue<string>(),
                    ScenarioVersion: scenario?["version"]?.GetValue<string>());
            })
            .OrderByDescending(session => session.StartedAtUtc)
            .ToList();
    }

    public async Task<ReviewResult> ReviewAsync(string sessionId, ReviewTrainingRequest request, string? organizationId = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.ReviewerId) || request.Decision is not ("approved" or "coaching_required" or "return_to_trainee"))
            return new(ReviewResultStatus.InvalidRequest, null, "Reviewer ID is required and the decision must be approved, coaching_required or return_to_trainee.");
        var session = await GetSessionAsync(sessionId, cancellationToken);
        if (session is null) return new(ReviewResultStatus.NotFound, null, "Training session was not found.");
        if (!string.IsNullOrWhiteSpace(organizationId) && !string.Equals(session.OrganizationId, organizationId, StringComparison.Ordinal)) return new(ReviewResultStatus.NotFound, null, "Training session was not found.");
        if (session.Status != "needs_review") return new(ReviewResultStatus.NotPendingReview, session.ToView(), "Only sessions in needs_review can be resolved by a trainer.");

        session.TrainerReview = new TrainerReview(request.ReviewerId, request.Decision, request.Notes, DateTimeOffset.UtcNow);
        if (request.Decision == "return_to_trainee")
        {
            var state = FindState(session.Definition, session.CurrentStateId);
            if (state is null) return new(ReviewResultStatus.InvalidRequest, session.ToView(), "The failed state is no longer available in this session.");
            session.Status = "active";
            session.Attempt = 1;
            session.LatestScore = null;
            session.LatestAssessment = null;
            session.Feedback = string.IsNullOrWhiteSpace(request.Notes)
                ? "Your trainer has returned this state for another attempt."
                : $"Trainer coaching: {request.Notes}";
            session.CustomerMessage = await _customerDialogue.GenerateAsync(state, session.Attempt, "trainer_returned", null, cancellationToken);
        }
        else
        {
            session.Status = "reviewed";
                session.CompletedAtUtc = DateTimeOffset.UtcNow;
            session.Feedback = request.Decision == "approved"
                ? "Trainer review approved the session."
                : "Trainer review recorded coaching required.";
        }
        await _store.SaveAsync(session.ToPersisted(), cancellationToken);
        return new(ReviewResultStatus.Recorded, session.ToView(), null);
    }

    public async Task<TrainingSessionView?> SubmitAsync(string sessionId, string response, CancellationToken cancellationToken = default)
    {
        var session = await GetSessionAsync(sessionId, cancellationToken);
        if (session is null || session.Status != "active") return null;
        if (string.IsNullOrWhiteSpace(response))
        {
            session.LatestScore = 0;
            session.Feedback = "A trainee response is required.";
            session.RecordInteraction(response, null, "rejected", session.CurrentStateId, "response_required");
            await _store.SaveAsync(session.ToPersisted(), cancellationToken);
            return session.ToView();
        }

        var state = FindState(session.Definition, session.CurrentStateId);
        if (state is null) return null;
        var assessment = await _assessor.AssessAsync(state, response, cancellationToken);
        session.LatestAssessment = assessment;
        var score = assessment.OverallScore;
        session.LatestScore = score;
        var failedCriticalRules = assessment.CriticalRuleChecks.Where(rule => !rule.Passed).ToList();

        if (failedCriticalRules.Count > 0)
        {
            const string retryReason = "critical_rule_failed";
            var maxAttempts = state["retryPolicy"]?["maxAttempts"]?.GetValue<int?>() ?? 1;
            if (session.Attempt < maxAttempts)
            {
                session.Feedback = "Retry this state because a critical rule was not satisfied.";
                session.RecordInteraction(response, assessment, "retry", session.CurrentStateId, retryReason);
                session.Attempt++;
                session.CustomerMessage = await _customerDialogue.GenerateAsync(state, session.Attempt, retryReason, response, cancellationToken);
            }
            else
            {
                session.Status = "needs_review";
                session.Feedback = "Maximum attempts reached. A trainer review is required.";
                session.RecordInteraction(response, assessment, "needs_review", null, failedCriticalRules.Count > 0 ? "critical_rule_failed" : "maximum_attempts_reached");
                session.CustomerMessage = null;
            }
            await _store.SaveAsync(session.ToPersisted(), cancellationToken);
            return session.ToView();
        }

        if (score < 70)
        {
            var maxAttempts = state["retryPolicy"]?["maxAttempts"]?.GetValue<int?>() ?? 1;
            if (session.Attempt < maxAttempts)
            {
                session.Feedback = $"Retry this state with a different customer reaction. Score: {score}.";
                session.RecordInteraction(response, assessment, "retry", session.CurrentStateId, "score_below_threshold");
                session.Attempt++;
                session.CustomerMessage = await _customerDialogue.GenerateAsync(state, session.Attempt, "score_below_threshold", response, cancellationToken);
                await _store.SaveAsync(session.ToPersisted(), cancellationToken);
                return session.ToView();
            }

            var progressionState = FindProgressionTransition(session.Definition, session.CurrentStateId);
            if (progressionState is null)
            {
                session.Status = "needs_review";
                session.Feedback = "No configured progression is available after the maximum state attempts.";
                session.RecordInteraction(response, assessment, "needs_review", null, "no_progression_transition");
                session.CustomerMessage = null;
                await _store.SaveAsync(session.ToPersisted(), cancellationToken);
                return session.ToView();
            }

            session.LearningGaps.Add(new LearningGap(
                session.CurrentStateId,
                session.Attempt,
                session.Interactions.Where(item => item.StateId == session.CurrentStateId).Select(item => item.Assessment?.OverallScore ?? 0).Append(score).ToArray(),
                assessment.Evidence.Where(item => !item.Met).ToArray(),
                assessment.Feedback,
                DateTimeOffset.UtcNow));
            session.RecordInteraction(response, assessment, "completed_with_gap", progressionState, "maximum_attempts_reached");

            if (progressionState == "END")
            {
                session.Status = "completed_with_gaps";
                session.CompletedAtUtc = DateTimeOffset.UtcNow;
                session.Feedback = "Scenario completed with one or more recorded learning gaps.";
                session.CustomerMessage = null;
            }
            else
            {
                session.CurrentStateId = progressionState;
                session.Attempt = 1;
                session.Feedback = "The state was completed with a learning gap. Continue to the next state.";
                var progressionStateDefinition = FindState(session.Definition, progressionState);
                if (progressionStateDefinition is null) throw new InvalidOperationException($"Transition target '{progressionState}' was not found.");
                session.CustomerMessage = await _customerDialogue.GenerateAsync(progressionStateDefinition, session.Attempt, "completed_with_gap", response, cancellationToken);
            }
            await _store.SaveAsync(session.ToPersisted(), cancellationToken);
            return session.ToView();
        }

        var nextState = FindScoreTransition(session.Definition, session.CurrentStateId, score);
        if (nextState is null)
        {
            session.Status = "needs_review";
            session.Feedback = "No permitted transition matches the assessment result.";
            session.RecordInteraction(response, assessment, "needs_review", null, "no_permitted_transition");
            session.CustomerMessage = null;
            await _store.SaveAsync(session.ToPersisted(), cancellationToken);
            return session.ToView();
        }
        if (nextState == "END")
        {
            session.Status = session.LearningGaps.Count > 0 ? "completed_with_gaps" : "completed";
            session.CompletedAtUtc = DateTimeOffset.UtcNow;
            session.Feedback = session.LearningGaps.Count > 0
                ? $"Scenario completed with {session.LearningGaps.Count} recorded learning gap(s). Final state score: {score}."
                : $"Scenario completed. Final state score: {score}.";
            session.RecordInteraction(response, assessment, "completed", "END", null);
            session.CustomerMessage = null;
            await _store.SaveAsync(session.ToPersisted(), cancellationToken);
            return session.ToView();
        }

        session.RecordInteraction(response, assessment, "advance", nextState, null);
        session.CurrentStateId = nextState;
        session.Attempt = 1;
        session.Feedback = $"State passed. Score: {score}.";
        var nextStateDefinition = FindState(session.Definition, nextState);
        if (nextStateDefinition is null) throw new InvalidOperationException($"Transition target '{nextState}' was not found.");
        session.CustomerMessage = await _customerDialogue.GenerateAsync(nextStateDefinition, session.Attempt, null, response, cancellationToken);
        await _store.SaveAsync(session.ToPersisted(), cancellationToken);
        return session.ToView();
    }

    private async Task<Session?> GetSessionAsync(string sessionId, CancellationToken cancellationToken)
    {
        if (_sessions.TryGetValue(sessionId, out var cached)) return cached;
        var persisted = await _store.GetAsync(sessionId, cancellationToken);
        if (persisted is null) return null;
        var restored = Session.FromPersisted(persisted);
        _sessions[sessionId] = restored;
        return restored;
    }

    private static JsonObject? FindState(JsonObject definition, string stateId) =>
        definition["states"]?.AsArray().OfType<JsonObject>().SingleOrDefault(s => s["id"]?.GetValue<string>() == stateId);

    private static string? FindScoreTransition(JsonObject definition, string stateId, int score)
    {
        return definition["transitions"]?.AsArray().OfType<JsonObject>()
            .Where(t => t["fromStateId"]?.GetValue<string>() == stateId)
            .Where(t => t["condition"]?["type"]?.GetValue<string>() == "score_threshold")
            .Where(t => score >= (t["condition"]?["minimumScore"]?.GetValue<int?>() ?? 101))
            .Select(t => t["toStateId"]?.GetValue<string>())
            .FirstOrDefault();
    }

    private static string? FindProgressionTransition(JsonObject definition, string stateId) =>
        definition["transitions"]?.AsArray().OfType<JsonObject>()
            .Where(transition => transition["fromStateId"]?.GetValue<string>() == stateId)
            .Where(transition => transition["condition"]?["type"]?.GetValue<string>() == "score_threshold")
            .OrderBy(transition => transition["condition"]?["minimumScore"]?.GetValue<int?>() ?? int.MaxValue)
            .Select(transition => transition["toStateId"]?.GetValue<string>())
            .FirstOrDefault();

    private static bool IsCompletionStatus(string status) => status is "completed" or "completed_with_gaps";

    private sealed class Session(string id, string traineeId, string organizationId, JsonObject definition, string currentStateId, int attempt, DateTimeOffset startedAtUtc)
    {
        public string Id { get; } = id;
        public string TraineeId { get; } = traineeId;
        public string OrganizationId { get; } = organizationId;
        public JsonObject Definition { get; } = definition;
        public string CurrentStateId { get; set; } = currentStateId;
        public int Attempt { get; set; } = attempt;
        public string Status { get; set; } = "active";
        public int? LatestScore { get; set; }
        public string? Feedback { get; set; }
        public AssessmentResult? LatestAssessment { get; set; }
        public string? CustomerMessage { get; set; }
        public TrainerReview? TrainerReview { get; set; }
        public DateTimeOffset StartedAtUtc { get; } = startedAtUtc;
        public DateTimeOffset? CompletedAtUtc { get; set; }
        public CompletedSessionReport? CompletedReport { get; set; }
        public List<LearningGap> LearningGaps { get; } = [];
        public List<TrainingInteraction> Interactions { get; } = [];
        public void RecordInteraction(string response, AssessmentResult? assessment, string outcome, string? nextStateId, string? retryReason) =>
            Interactions.Add(new TrainingInteraction(Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, CurrentStateId, Attempt, response, assessment, outcome, nextStateId, retryReason, CustomerMessage));
        public TrainingSessionView ToView()
        {
            var scenario = Definition["scenario"] as JsonObject;
            return new(
                Id,
                TraineeId,
                OrganizationId,
                CurrentStateId,
                Attempt,
                Status,
                LatestScore,
                Feedback,
                LatestAssessment,
                Interactions.AsReadOnly(),
                CustomerMessage,
                TrainerReview,
                StartedAtUtc,
                CompletedAtUtc,
                CompletedReport: CompletedReport,
                LearningGaps: LearningGaps.AsReadOnly(),
                ScenarioId: scenario?["id"]?.GetValue<string>(),
                ScenarioName: scenario?["name"]?.GetValue<string>(),
                ScenarioVersion: scenario?["version"]?.GetValue<string>());
        }
        public PersistedTrainingSession ToPersisted() => new(Id, TraineeId, Definition, CurrentStateId, Attempt, Status, LatestScore, Feedback, LatestAssessment, Interactions, CustomerMessage, TrainerReview, OrganizationId, StartedAtUtc, CompletedAtUtc, CompletedReport, LearningGaps);
        public static Session FromPersisted(PersistedTrainingSession data)
        {
            var inferredStart = data.StartedAtUtc ?? data.Interactions?.OrderBy(item => item.SubmittedAtUtc).FirstOrDefault()?.SubmittedAtUtc ?? DateTimeOffset.UtcNow;
            var session = new Session(data.SessionId, data.TraineeId, data.OrganizationId, data.Definition, data.CurrentStateId, data.Attempt, inferredStart)
            {
                Status = data.Status,
                LatestScore = data.LatestScore,
                Feedback = data.Feedback,
                LatestAssessment = data.LatestAssessment,
                CustomerMessage = data.CustomerMessage,
                TrainerReview = data.TrainerReview,
                CompletedReport = data.CompletedReport,
                CompletedAtUtc = data.CompletedAtUtc ?? (IsCompletionStatus(data.Status) ? data.Interactions?.OrderBy(item => item.SubmittedAtUtc).LastOrDefault()?.SubmittedAtUtc : data.Status == "reviewed" ? data.TrainerReview?.ReviewedAtUtc : null)
            };
            return session.WithInteractions(data.Interactions).WithLearningGaps(data.LearningGaps);
        }

        private Session WithInteractions(IReadOnlyList<TrainingInteraction>? interactions)
        {
            if (interactions is not null) Interactions.AddRange(interactions);
            return this;
        }

        private Session WithLearningGaps(IReadOnlyList<LearningGap>? learningGaps)
        {
            if (learningGaps is not null) LearningGaps.AddRange(learningGaps);
            return this;
        }
    }
}

public sealed class DeterministicResponseAssessor : IResponseAssessor
{
    public Task<AssessmentResult> AssessAsync(JsonObject state, string response, CancellationToken cancellationToken = default)
    {
        var stateId = state["id"]?.GetValue<string>() ?? "";
        var text = response.ToLowerInvariant();
        var fallbackSignals = stateId switch
        {
            "S01_GREETING" => new[] { new[] { "help" }, new[] { "sorry" } },
            "S02_UNDERSTAND" => new[] { new[] { "charged twice" }, new[] { "frustrat" } },
            "S03_INVESTIGATE" => new[] { new[] { "transaction", "reference" }, new[] { "transaction", "reference" } },
            "S04_RESOLVE" => new[] { new[] { "reversal" }, new[] { "business day" } },
            "S05_CONFIRM" => new[] { new[] { "confirm" }, new[] { "business day" } },
            _ => []
        };
        var measures = state["evaluation"]?["measurements"]?.AsArray().OfType<JsonObject>().ToList() ?? [];
        var evidence = measures.Select((measure, index) =>
        {
            var signals = index < fallbackSignals.Length ? fallbackSignals[index] : [];
            var met = signals.Length > 0 && signals.All(text.Contains);
            return new AssessmentEvidence(
                measure["measurementId"]?.GetValue<string>() ?? "UNKNOWN",
                met,
                met ? response : null,
                met ? 8 : 0);
        }).ToList();
        var criticalRules = state["evaluation"]?["criticalRules"]?.AsArray().OfType<JsonObject>()
            .Select(rule => new CriticalRuleCheck(rule["id"]?.GetValue<string>() ?? "UNKNOWN", true, "Deterministic placeholder passed."))
            .ToList() ?? [];
        var score = AssessmentScoring.CalculateOverallScore(state, evidence);
        var passed = evidence.All(e => e.Met);
        return Task.FromResult(new AssessmentResult(score, evidence, criticalRules,
            passed
                ? "Configured response behaviours were detected by the system fallback."
                : "One or more configured response behaviours were not detected by the system fallback."));
    }
}
