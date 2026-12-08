using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace ScenarioValidation.Api.Services;

public sealed record InteractionReport(string InteractionId, string Summary, IReadOnlyList<string> Strengths, IReadOnlyList<string> DevelopmentAreas, string CoachingSuggestion);
public sealed record CompletedSessionReport(string OverallSummary, string PerformanceSummary, IReadOnlyList<InteractionReport> Interactions, IReadOnlyList<string> Strengths, IReadOnlyList<string> DevelopmentAreas, IReadOnlyList<string> RecommendedNextSteps, string GeneratedBy, DateTimeOffset GeneratedAtUtc);

public interface ICompletedSessionReportGenerator
{
    Task<CompletedSessionReport> GenerateAsync(TrainingSessionView session, CancellationToken cancellationToken = default);
}

public sealed class DeterministicCompletedSessionReportGenerator : ICompletedSessionReportGenerator
{
    public Task<CompletedSessionReport> GenerateAsync(TrainingSessionView session, CancellationToken cancellationToken = default)
    {
        var reports = session.Interactions.Select((item, index) =>
        {
            var assessment = item.Assessment;
            var met = assessment?.Evidence.Count(evidence => evidence.Met) ?? 0;
            var total = assessment?.Evidence.Count ?? 0;
            var summary = assessment is null
                ? $"Interaction {index + 1} was completed without a recorded assessment."
                : $"Interaction {index + 1} scored {assessment.OverallScore} and met {met} of {total} recorded measures. {assessment.Feedback}";
            var strengths = assessment?.Evidence.Where(evidence => evidence.Met).Select(evidence => $"Met {evidence.MeasurementId}.").ToArray() ?? [];
            var gaps = assessment?.Evidence.Where(evidence => !evidence.Met).Select(evidence => $"Improve {evidence.MeasurementId}.").ToArray() ?? [];
            return new InteractionReport(item.InteractionId, summary, strengths, gaps, gaps.Length > 0 ? gaps[0] : "Continue applying the successful response approach.");
        }).ToArray();
        var strengths = reports.SelectMany(report => report.Strengths).Distinct().ToArray();
        var gaps = reports.SelectMany(report => report.DevelopmentAreas).Distinct().ToArray();
        var gapSummary = session.LearningGaps is { Count: > 0 }
            ? $" The session recorded {session.LearningGaps.Count} learning gap(s) for targeted follow-up."
            : string.Empty;
        return Task.FromResult(new CompletedSessionReport(
            $"The trainee completed this session with a final score of {session.LatestScore?.ToString() ?? "not recorded"} across {session.Interactions.Count} interactions.{gapSummary}",
            session.LatestAssessment?.Feedback ?? session.Feedback ?? "The session completed successfully.",
            reports,
            strengths,
            gaps,
            gaps.Length > 0 ? gaps : ["Continue practising the successful behaviours demonstrated in this session."],
            "deterministic",
            DateTimeOffset.UtcNow));
    }
}

public sealed class OpenAiCompletedSessionReportGenerator(HttpClient client, IOptions<OpenAiAssessmentOptions> options, DeterministicCompletedSessionReportGenerator fallback, ILogger<OpenAiCompletedSessionReportGenerator> logger) : ICompletedSessionReportGenerator
{
    private readonly OpenAiAssessmentOptions _options = options.Value;

    public async Task<CompletedSessionReport> GenerateAsync(TrainingSessionView session, CancellationToken cancellationToken = default)
    {
        var key = _options.ResolveApiKey();
        if (string.IsNullOrWhiteSpace(key)) return await fallback.GenerateAsync(session, cancellationToken);
        try
        {
            var transcript = session.Interactions.Select(item => new
            {
                item.InteractionId, item.StateId, item.Attempt, item.CustomerMessage, item.Response, item.Outcome,
                Assessment = item.Assessment is null ? null : new { item.Assessment.OverallScore, item.Assessment.Feedback, item.Assessment.Evidence, item.Assessment.CriticalRuleChecks }
            });
            var body = new JsonObject
            {
                ["model"] = _options.Model,
                ["instructions"] = "Write a trainer-facing completed training-session report using only the supplied transcript, structured assessments, and recorded learning gaps. Do not invent facts, policies, customer statements, evidence, or scores. Explain learning gaps accurately as gaps, never as passes. Return concise JSON matching the schema.",
                ["input"] = JsonSerializer.Serialize(new { session.LatestScore, session.Feedback, session.LearningGaps, transcript }),
                ["text"] = new JsonObject { ["format"] = new JsonObject { ["type"] = "json_schema", ["name"] = "completed_session_report", ["strict"] = true, ["schema"] = Schema() } }
            };
            using var request = new HttpRequestMessage(HttpMethod.Post, _options.Endpoint) { Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json") };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
            using var response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode) return await fallback.GenerateAsync(session, cancellationToken);
            var text = ExtractOutputText(await response.Content.ReadAsStringAsync(cancellationToken));
            var report = JsonSerializer.Deserialize<CompletedSessionReport>(text, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            return report is null ? await fallback.GenerateAsync(session, cancellationToken) : report with { GeneratedBy = "openai", GeneratedAtUtc = DateTimeOffset.UtcNow };
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "OpenAI completed-session report generation failed for session {SessionId}; using the deterministic fallback.", session.SessionId);
            return await fallback.GenerateAsync(session, cancellationToken);
        }
    }

    private static JsonObject Schema() => new()
    {
        ["type"] = "object",
        ["properties"] = new JsonObject
        {
            ["overallSummary"] = new JsonObject { ["type"] = "string" }, ["performanceSummary"] = new JsonObject { ["type"] = "string" },
            ["interactions"] = new JsonObject { ["type"] = "array", ["items"] = InteractionSchema() },
            ["strengths"] = Strings(), ["developmentAreas"] = Strings(), ["recommendedNextSteps"] = Strings()
        },
        ["required"] = new JsonArray("overallSummary", "performanceSummary", "interactions", "strengths", "developmentAreas", "recommendedNextSteps"), ["additionalProperties"] = false
    };
    private static JsonObject InteractionSchema() => new() { ["type"] = "object", ["properties"] = new JsonObject { ["interactionId"] = new JsonObject { ["type"] = "string" }, ["summary"] = new JsonObject { ["type"] = "string" }, ["strengths"] = Strings(), ["developmentAreas"] = Strings(), ["coachingSuggestion"] = new JsonObject { ["type"] = "string" } }, ["required"] = new JsonArray("interactionId", "summary", "strengths", "developmentAreas", "coachingSuggestion"), ["additionalProperties"] = false };
    private static JsonObject Strings() => new() { ["type"] = "array", ["items"] = new JsonObject { ["type"] = "string" } };
    private static string ExtractOutputText(string responseJson)
    {
        var root = JsonNode.Parse(responseJson)?.AsObject() ?? throw new InvalidOperationException("OpenAI returned invalid JSON.");
        if (root["output_text"]?.GetValue<string>() is { Length: > 0 } directOutput) return directOutput;
        var output = root["output"]?.AsArray()
            .OfType<JsonObject>()
            .SelectMany(item => item["content"]?.AsArray().OfType<JsonObject>() ?? [])
            .FirstOrDefault(content => content["type"]?.GetValue<string>() == "output_text")?["text"]?.GetValue<string>();
        return string.IsNullOrWhiteSpace(output)
            ? throw new InvalidOperationException("OpenAI response did not contain structured report text.")
            : output;
    }
}
