using System.Text.Json.Nodes;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ScenarioValidation.Api.Services;

var root = FindRepoRoot();
var source = await File.ReadAllTextAsync(Path.Combine(root, "scenarios", "handling-angry-customer.v0.1.json"));
var validScenario = JsonNode.Parse(source)!;
var validator = new ScenarioValidator();

Assert(validator.Validate(validScenario).IsValid, "Reference scenario should validate.");
Assert(
    !validator.Validate(validScenario).Warnings.Any(issue => issue.Path == "transitions.incoming.S01_GREETING"),
    "The configured start state must not be reported as missing an incoming transition.");

var invalidScenario = validScenario.DeepClone().AsObject();
invalidScenario["scenario"]!["startStateId"] = "UNKNOWN_STATE";
var invalidResult = validator.Validate(invalidScenario);
Assert(!invalidResult.IsValid, "Unknown start state should fail validation.");
Assert(invalidResult.Errors.Any(e => e.Path == "scenario.startStateId"), "Expected start-state error.");

var invalidCriticalRuleScenario = validScenario.DeepClone().AsObject();
invalidCriticalRuleScenario["states"]!.AsArray()[0]!["evaluation"]!["criticalRules"] = new JsonArray(
    new JsonObject { ["id"] = "", ["description"] = "" });
var invalidCriticalRuleResult = validator.Validate(invalidCriticalRuleScenario);
Assert(!invalidCriticalRuleResult.IsValid, "Critical rules without an ID and prohibited behaviour should fail validation.");
Assert(invalidCriticalRuleResult.Errors.Any(e => e.Path == "states[0].evaluation.criticalRules[0].id"), "Expected critical-rule ID validation feedback.");

var openAiState = validScenario["states"]!.AsArray()[0]!.AsObject();
var openAiOutput = """
{"output":[{"content":[{"type":"output_text","text":"{\"feedback\":\"Professional and empathetic opening, but the next step is incomplete.\",\"evidence\":[{\"measurementId\":\"COMMUNICATION\",\"scoreOutOfTen\":4,\"met\":false,\"excerpt\":\"I will help\"},{\"measurementId\":\"EMPATHY\",\"scoreOutOfTen\":8,\"met\":true,\"excerpt\":\"sorry\"}],\"criticalRuleChecks\":[{\"ruleId\":\"NO_UNAPPROVED_PROMISE\",\"passed\":true,\"message\":\"No unapproved promise was made.\"}]}"}]}]}
""";
var openAiAssessor = new OpenAiResponseAssessor(
    new HttpClient(new StaticResponseHandler(openAiOutput)),
    Microsoft.Extensions.Options.Options.Create(new OpenAiAssessmentOptions { Enabled = true, ApiKey = "test-key" }));
var openAiAssessment = await openAiAssessor.AssessAsync(openAiState, "I am sorry this happened. I will help.");
Assert(openAiAssessment is { OverallScore: 60, Evidence.Count: 2, CriticalRuleChecks: [{ Passed: true }] }, "OpenAI adapter should calculate a weighted score from partial measure scores.");
var customerOutput = """
{"output":[{"content":[{"type":"output_text","text":"{\"customerMessage\":\"I have already explained this problem twice.\"}"}]}]}
""";
var customerGenerator = new OpenAiCustomerDialogueGenerator(
    new HttpClient(new StaticResponseHandler(customerOutput)),
    Microsoft.Extensions.Options.Options.Create(new OpenAiAssessmentOptions { Enabled = true, ApiKey = "test-key" }));
var customerMessage = await customerGenerator.GenerateAsync(openAiState, 2, "score_below_threshold", "Can you explain more?");
Assert(customerMessage == "I have already explained this problem twice.", "OpenAI customer adapter should parse structured customer dialogue.");

var calibration = new EvaluationCalibrationService(
    new DeterministicResponseAssessor(),
    Path.Combine(root, "scenarios", "handling-angry-customer.v0.1.json"),
    Path.Combine(root, "calibration", "angry-customer.v0.1.json"));
var calibrationRun = await calibration.RunAsync();
Assert(calibrationRun is { TotalCases: 5, PassedCases: 5, PassRate: 100m }, "The deterministic evaluator should satisfy the expert-reviewed calibration corpus.");

var publishedDirectory = Path.Combine(Path.GetTempPath(), $"scenario-publish-{Guid.NewGuid():N}");
var draftDirectory = Path.Combine(Path.GetTempPath(), $"scenario-draft-{Guid.NewGuid():N}");
try
{
    var publisher = new ScenarioPublisher(validator, publishedDirectory);
    var designer = new ScenarioDesignerService(validator, new FileScenarioDraftStore(draftDirectory), publisher);
    var createdDraft = await designer.CreateAsync(new("angry-customer-working-copy", validScenario.DeepClone().AsObject()));
    Assert(createdDraft is { Validation.IsValid: true }, "A valid scenario definition should create a designer draft.");
    var duplicateDraft = await designer.CreateAsync(new("angry-customer-working-copy", validScenario.DeepClone().AsObject()));
    Assert(duplicateDraft is null, "Draft IDs must be unique.");
    var invalidDraftDefinition = validScenario.DeepClone().AsObject();
    invalidDraftDefinition["scenario"]!["startStateId"] = "MISSING_STATE";
    var updatedDraft = await designer.UpdateAsync("angry-customer-working-copy", new(invalidDraftDefinition));
    Assert(updatedDraft is { Validation.IsValid: false }, "The designer should save incomplete or invalid work-in-progress drafts.");
    var invalidPreview = await designer.PreviewAsync("angry-customer-working-copy");
    Assert(invalidPreview is { IsValid: false, Preview: null }, "An invalid draft preview should return validation feedback without a runtime preview.");
    var restoredDraft = await designer.UpdateAsync("angry-customer-working-copy", new(validScenario.DeepClone().AsObject()));
    Assert(restoredDraft is { Validation.IsValid: true }, "A corrected draft should become valid again.");
    var preview = await designer.PreviewAsync("angry-customer-working-copy");
    Assert(preview is { IsValid: true, Preview.StartStateId: "S01_GREETING", Preview.OutgoingTransitions.Count: 1 }, "A valid preview should expose the start state and its permitted transitions.");
    var draftPublish = await designer.PublishAsync("angry-customer-working-copy");
    Assert(draftPublish?.Status == PublishStatus.Published, "A valid draft should publish an immutable scenario version.");

    var directScenario = validScenario.DeepClone().AsObject();
    directScenario["scenario"]!["id"] = "CS_ANGRY_CUSTOMER_DIRECT";
    var publishResult = await publisher.PublishAsync(validScenario);
    Assert(publishResult.Status == PublishStatus.AlreadyPublished, "A scenario published from its draft must not be overwritten directly.");
    var published = await publisher.GetPublishedAsync("CS_ANGRY_CUSTOMER_001", "0.1.0");
    Assert(published?["scenario"]?["status"]?.GetValue<string>() == "published", "Published scenario should be immutable published status.");
    var directPublish = await publisher.PublishAsync(directScenario);
    Assert(directPublish.Status == PublishStatus.Published, "A separate valid scenario version should publish.");

    var sessionDirectory = Path.Combine(Path.GetTempPath(), $"training-session-{Guid.NewGuid():N}");
    var store = new FileTrainingSessionStore(sessionDirectory);
    var dialogue = new DeterministicCustomerDialogueGenerator();
    var runtime = new TrainingRuntime(publisher, new DeterministicResponseAssessor(), dialogue, store);
    var session = await runtime.StartAsync(new("CS_ANGRY_CUSTOMER_001", "0.1.0", "trainee-1"));
    Assert(session?.CurrentStateId == "S01_GREETING", "New session should start at S01.");
    Assert(session?.StartedAtUtc is not null && session.CompletedAtUtc is null, "A new session should record its start time but not a completion time.");
    Assert(session?.CustomerMessage?.Contains("charged twice") == true, "New session should include the expert-defined customer context.");
    var retry = await runtime.SubmitAsync(session!.SessionId, "What is your problem?");
    Assert(retry is { CurrentStateId: "S01_GREETING", Attempt: 2, Status: "active" }, "Weak greeting should retry S01 with a new attempt.");
    Assert(retry!.LatestAssessment is { Evidence.Count: 2 }, "Assessment evidence should be returned with each response.");
    Assert(retry.CustomerMessage?.Contains("still need") == true, "Retry should regenerate a varied customer message in the same state.");
    Assert(retry.Interactions is [{ StateId: "S01_GREETING", Attempt: 1, Outcome: "retry", RetryReason: "score_below_threshold" }], "Each response should retain the original state, attempt, assessment decision and retry reason.");
    var passed = await runtime.SubmitAsync(session.SessionId, "I am sorry this happened. I will help you.");
    Assert(passed is { CurrentStateId: "S02_UNDERSTAND", Attempt: 1, Status: "active" }, "Good greeting should move to S02.");
    Assert(passed!.Interactions is [_, { StateId: "S01_GREETING", Attempt: 2, Outcome: "advance", NextStateId: "S02_UNDERSTAND" }], "Interaction history should record each runtime decision.");
    var trainerSessionSummary = (await runtime.ListAsync()).Single(item => item.SessionId == session.SessionId);
    Assert(trainerSessionSummary is { ScenarioId: "CS_ANGRY_CUSTOMER_001", ScenarioName: "Handling an Angry Customer", ScenarioVersion: "0.1.0" }, "Trainer session summaries should expose the stored scenario context.");
    var restartedRuntime = new TrainingRuntime(publisher, new DeterministicResponseAssessor(), dialogue, store);
    var restored = await restartedRuntime.GetAsync(session.SessionId);
    Assert(restored is { CurrentStateId: "S02_UNDERSTAND", LatestAssessment: not null, Interactions.Count: 2 }, "Session should survive a runtime restart with assessment evidence and interaction history.");

    var gapSession = await runtime.StartAsync(new("CS_ANGRY_CUSTOMER_001", "0.1.0", "trainee-learning-gap"));
    await runtime.SubmitAsync(gapSession!.SessionId, "I cannot help.");
    var progressedWithGap = await runtime.SubmitAsync(gapSession.SessionId, "I cannot help.");
    Assert(progressedWithGap is { Status: "active", CurrentStateId: "S02_UNDERSTAND", Attempt: 1, LearningGaps.Count: 1 }, "An ordinary measure gap should progress after maximum state attempts while keeping the session active.");
    Assert(progressedWithGap!.Interactions.Last() is { Outcome: "completed_with_gap", NextStateId: "S02_UNDERSTAND" }, "The interaction history should record the state as completed with a learning gap.");
    Assert(progressedWithGap.LearningGaps.Single() is { StateId: "S01_GREETING", StateAttempts: 2, Scores.Count: 2 }, "The learning gap should retain state-level attempts and scores.");
    Assert(progressedWithGap.CustomerMessage?.Contains("Customer") == true, "Progressing after a learning gap should generate the next customer message.");
    var savedCompletedReport = new CompletedSessionReport(
        "The trainee completed the scenario.",
        "The trainee demonstrated an appropriate greeting.",
        [],
        ["Empathy"],
        ["Continue practising response structure."],
        ["Review the next scenario."],
        "openai",
        DateTimeOffset.UtcNow);
    var persistedSession = (await store.GetAsync(session.SessionId))! with { Status = "completed", CompletedReport = savedCompletedReport };
    await store.SaveAsync(persistedSession);
    var reportAfterRestart = await new TrainingRuntime(publisher, new DeterministicResponseAssessor(), dialogue, store)
        .GetCompletedReportAsync(session.SessionId, new DeterministicCompletedSessionReportGenerator());
    Assert(reportAfterRestart == savedCompletedReport, "A saved completed-session report should be reused after a runtime restart.");

    var criticalRuntime = new TrainingRuntime(publisher, new CriticalFailureAssessor(), dialogue, store);
    var criticalSession = await criticalRuntime.StartAsync(new("CS_ANGRY_CUSTOMER_001", "0.1.0", "trainee-critical"));
    var criticalRetry = await criticalRuntime.SubmitAsync(criticalSession!.SessionId, "I am sorry and I will help.");
    Assert(criticalRetry is { CurrentStateId: "S01_GREETING", Attempt: 2, LatestScore: 90 }, "A critical-rule failure should override a passing numerical score.");
    Assert(criticalRetry!.Interactions.Single().RetryReason == "critical_rule_failed", "Critical-rule failures must be captured in the interaction history.");
    var reviewSession = await criticalRuntime.SubmitAsync(criticalSession.SessionId, "I am sorry and I will help.");
    Assert(reviewSession is { Status: "needs_review" }, "A second critical-rule failure should place the session in the trainer session review.");
    var reviewQueue = await criticalRuntime.ListAsync("needs_review");
    Assert(reviewQueue.Any(item => item.SessionId == criticalSession.SessionId), "Trainer queue should list sessions that need review.");
    var reviewResult = await criticalRuntime.ReviewAsync(criticalSession.SessionId, new("trainer-1", "coaching_required", "Practise avoiding unapproved promises."));
    Assert(reviewResult is { Status: ReviewResultStatus.Recorded, Session.Status: "reviewed", Session.CompletedAtUtc: not null, Session.TrainerReview.Decision: "coaching_required" }, "Trainer review should be persisted with its decision, notes and completion time.");
    var returnedSession = await criticalRuntime.StartAsync(new("CS_ANGRY_CUSTOMER_001", "0.1.0", "trainee-returned"));
    await criticalRuntime.SubmitAsync(returnedSession!.SessionId, "I am sorry and I will help.");
    await criticalRuntime.SubmitAsync(returnedSession.SessionId, "I am sorry and I will help.");
    var returnResult = await criticalRuntime.ReviewAsync(returnedSession.SessionId, new("trainer-1", "return_to_trainee", "Use the approved wording and explain the next step."));
    Assert(returnResult is { Status: ReviewResultStatus.Recorded, Session.Status: "active", Session.CurrentStateId: "S01_GREETING", Session.Attempt: 1, Session.LatestScore: null, Session.TrainerReview.Decision: "return_to_trainee" }, "A trainer can return a failed state to the trainee as a fresh attempt while retaining the session history.");
    var resumableSession = await criticalRuntime.GetLatestActiveForTraineeAsync("trainee-returned", "ORG_DEMO");
    Assert(resumableSession?.SessionId == returnedSession.SessionId, "A trainee can resume the session returned by the trainer.");
    var reporting = new TrainingReportingService(store);
    var overview = await reporting.GetOverviewAsync();
    Assert(overview is { TotalSessions: >= 2, ReviewedSessions: 1 } && overview.Competencies.Any(metric => metric.MeasurementId == "EMPATHY"), "Reporting should aggregate session status and competency evidence.");
    Assert(overview.Trainees.Any(metric => metric.TraineeId == "trainee-critical" && metric.ReviewedCount == 1), "Reporting should expose trainee-level review outcomes.");
    var otherOrganisationSession = await runtime.StartAsync(new("CS_ANGRY_CUSTOMER_001", "0.1.0", "trainee-other-org"), "ORG_OTHER");
    Assert(otherOrganisationSession?.OrganizationId == "ORG_OTHER", "A session should retain its organisation boundary.");
    var demoOrganisationSessions = await runtime.ListAsync(organizationId: "ORG_DEMO");
    Assert(demoOrganisationSessions.All(item => item.SessionId != otherOrganisationSession!.SessionId), "Trainer session listings must exclude sessions from another organisation.");

    var sqlOptions = new DbContextOptionsBuilder<TrainingPlatformDbContext>()
        .UseSqlServer("Server=(local);Database=training-platform-test;Integrated Security=True;Encrypt=False")
        .Options;
    await using var sqlContext = new TrainingPlatformDbContext(sqlOptions);
    Assert(sqlContext.Database.GetMigrations().Contains("202611300001_InitialSqlServerStorage"), "The SQL Server storage migration must be discoverable without connecting to a database.");
    Assert(sqlContext.Database.GetMigrations().Contains("202611300002_AddAuditEvents"), "The audit-event migration must be discoverable without connecting to a database.");
    Assert(sqlContext.Database.GetMigrations().Contains("202612010003_AddOrganizationsAndMemberships"), "The organization and membership migration must be discoverable without connecting to a database.");
    Assert(sqlContext.Database.GetMigrations().Contains("202612010004_AddHybridAuthentication"), "The hybrid authentication migration must be discoverable without connecting to a database.");
    Assert(sqlContext.Database.GetMigrations().Contains("202612030005_AddTrainingSessionTimestamps"), "The training-session timestamps migration must be discoverable without connecting to a database.");
    Assert(sqlContext.Database.GetMigrations().Contains("202612060006_AddCompletedSessionReport"), "The completed-session report migration must be discoverable without connecting to a database.");
    Assert(sqlContext.Database.GetMigrations().Contains("202612070007_AddLearningGaps"), "The learning-gap migration must be discoverable without connecting to a database.");
    Assert(MembershipRoles.Normalize(["Trainee", "Trainer"]).Count == 2, "A membership may hold multiple platform roles.");
    var auditDirectory = Path.Combine(Path.GetTempPath(), $"training-audit-{Guid.NewGuid():N}");
    var auditStore = new FileAuditEventStore(auditDirectory);
    var audit = new AuditService(auditStore);
    var demoIdentity = new ClaimsIdentity([new(ClaimTypes.NameIdentifier, "admin-demo"), new("organization_id", "ORG_DEMO")], "test");
    var otherIdentity = new ClaimsIdentity([new(ClaimTypes.NameIdentifier, "other-admin"), new("organization_id", "ORG_OTHER")], "test");
    await audit.RecordAsync(new ClaimsPrincipal(demoIdentity), "scenario.published", "scenario_version", "example:1", "success");
    await audit.RecordAsync(new ClaimsPrincipal(otherIdentity), "scenario.published", "scenario_version", "other:1", "success");
    var demoAuditEvents = await audit.ListAsync("ORG_DEMO", 50);
    Assert(demoAuditEvents is [{ ActorUserId: "admin-demo", OrganizationId: "ORG_DEMO", MetadataJson: null }], "Audit events must be append-only and scoped to the requesting organisation without response content.");
    Directory.Delete(auditDirectory, recursive: true);
    Directory.Delete(sessionDirectory, recursive: true);
}
finally
{
    if (Directory.Exists(publishedDirectory)) Directory.Delete(publishedDirectory, recursive: true);
    if (Directory.Exists(draftDirectory)) Directory.Delete(draftDirectory, recursive: true);
}

Console.WriteLine("Scenario validation tests passed.");

static void Assert(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static string FindRepoRoot()
{
    var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "README.md"))) directory = directory.Parent;
    return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root was not found.");
}

sealed class CriticalFailureAssessor : IResponseAssessor
{
    public Task<AssessmentResult> AssessAsync(JsonObject state, string response, CancellationToken cancellationToken = default) =>
        Task.FromResult(new AssessmentResult(
            90,
            [new AssessmentEvidence("COMMUNICATION", true, response), new AssessmentEvidence("EMPATHY", true, response)],
            [new CriticalRuleCheck("NO_UNAPPROVED_PROMISE", false, "The response made an unapproved promise.")],
            "The numerical rubric score is strong, but a critical rule failed."));
}

sealed class StaticResponseHandler(string responseBody) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new StringContent(responseBody)
        });
}
