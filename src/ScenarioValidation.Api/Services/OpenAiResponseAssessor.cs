using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace ScenarioValidation.Api.Services;

public sealed class OpenAiAssessmentOptions
{
    public bool Enabled { get; set; }
    public string Model { get; set; } = "gpt-4o-mini";
    public string Endpoint { get; set; } = "https://api.openai.com/v1/responses";
    public string? ApiKey { get; set; }

    public string? ResolveApiKey() => string.IsNullOrWhiteSpace(ApiKey)
        ? Environment.GetEnvironmentVariable("OPENAI_API_KEY")
        : ApiKey;
}

/// <summary>
/// Calls the OpenAI Responses API for a constrained assessment. This class evaluates a response;
/// it never selects the next training state.
/// </summary>
public sealed class OpenAiResponseAssessor(HttpClient client, IOptions<OpenAiAssessmentOptions> options) : IResponseAssessor
{
    private readonly HttpClient _client = client;
    private readonly OpenAiAssessmentOptions _options = options.Value;

    public async Task<AssessmentResult> AssessAsync(JsonObject state, string response, CancellationToken cancellationToken = default)
    {
        var apiKey = _options.ResolveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("OpenAI assessment is enabled but no API key was configured. Set OPENAI_API_KEY or OpenAI__ApiKey.");

        var requestBody = BuildRequest(state, response);
        using var request = new HttpRequestMessage(HttpMethod.Post, _options.Endpoint)
        {
            Content = new StringContent(requestBody.ToJsonString(), Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        using var apiResponse = await _client.SendAsync(request, cancellationToken);
        var responseJson = await apiResponse.Content.ReadAsStringAsync(cancellationToken);
        if (!apiResponse.IsSuccessStatusCode)
            throw new HttpRequestException($"OpenAI assessment request failed with {(int)apiResponse.StatusCode}: {responseJson}");

        var output = ExtractOutputText(responseJson);
        return ParseAndValidateAssessment(output, state);
    }

    private JsonObject BuildRequest(JsonObject state, string response)
    {
        var evaluation = state["evaluation"]?.AsObject() ?? throw new InvalidOperationException("State has no evaluation definition.");
        var measurements = evaluation["measurements"]?.AsArray().OfType<JsonObject>().ToList() ?? [];
        var criticalRules = evaluation["criticalRules"]?.AsArray().OfType<JsonObject>().ToList() ?? [];
        var stateId = state["id"]?.GetValue<string>() ?? "UNKNOWN";
        var objective = state["objective"]?.GetValue<string>() ?? "";

        var rubric = new JsonObject
        {
            ["stateId"] = stateId,
            ["objective"] = objective,
            ["measurements"] = new JsonArray(measurements.Select(item => new JsonObject
            {
                ["id"] = item["measurementId"]?.GetValue<string>(),
                ["weight"] = item["weight"]?.GetValue<int?>(),
                ["criteria"] = item["criteria"]?.DeepClone()
            }).ToArray()),
            ["criticalRules"] = new JsonArray(criticalRules.Select(item => new JsonObject
            {
                ["id"] = item["id"]?.GetValue<string>(),
                ["description"] = item["description"]?.GetValue<string>()
            }).ToArray())
        };

        var instructions = "You assess a trainee response against exactly the supplied rubric. " +
            "Return all measurement IDs and all critical-rule IDs exactly once. " +
            "Do not decide the next state, recommend a transition, or invent policies. " +
            "Give every measure a scoreOutOfTen from 0 to 10, including partial credit where some criteria are met but key content is missing. " +
            "Set met to true only when the measure is at least 7 out of 10. For evidence excerpt use an exact short quote from the trainee response, or an empty string when unmet.";

        return new JsonObject
        {
            ["model"] = _options.Model,
            ["instructions"] = instructions,
            ["input"] = $"Rubric:\n{rubric.ToJsonString()}\n\nTrainee response:\n{response}",
            ["text"] = new JsonObject
            {
                ["format"] = new JsonObject
                {
                    ["type"] = "json_schema",
                    ["name"] = "training_assessment",
                    ["strict"] = true,
                    ["schema"] = BuildAssessmentSchema(measurements, criticalRules)
                }
            }
        };
    }

    private static JsonObject BuildAssessmentSchema(IReadOnlyList<JsonObject> measurements, IReadOnlyList<JsonObject> criticalRules)
    {
        var measurementIds = new JsonArray(measurements.Select(item => JsonValue.Create(item["measurementId"]?.GetValue<string>())).ToArray());
        var ruleIds = new JsonArray(criticalRules.Select(item => JsonValue.Create(item["id"]?.GetValue<string>())).ToArray());
        var evidence = new JsonObject
        {
            ["type"] = "object",
            ["properties"] = new JsonObject
            {
                ["measurementId"] = new JsonObject { ["type"] = "string", ["enum"] = measurementIds },
                ["scoreOutOfTen"] = new JsonObject { ["type"] = "integer", ["minimum"] = 0, ["maximum"] = 10 },
                ["met"] = new JsonObject { ["type"] = "boolean" },
                ["excerpt"] = new JsonObject { ["type"] = "string" }
            },
            ["required"] = new JsonArray("measurementId", "scoreOutOfTen", "met", "excerpt"),
            ["additionalProperties"] = false
        };
        var rule = new JsonObject
        {
            ["type"] = "object",
            ["properties"] = new JsonObject
            {
                ["ruleId"] = new JsonObject { ["type"] = "string", ["enum"] = ruleIds },
                ["passed"] = new JsonObject { ["type"] = "boolean" },
                ["message"] = new JsonObject { ["type"] = "string" }
            },
            ["required"] = new JsonArray("ruleId", "passed", "message"),
            ["additionalProperties"] = false
        };
        return new JsonObject
        {
            ["type"] = "object",
            ["properties"] = new JsonObject
            {
                ["feedback"] = new JsonObject { ["type"] = "string" },
                ["evidence"] = new JsonObject { ["type"] = "array", ["minItems"] = measurements.Count, ["maxItems"] = measurements.Count, ["items"] = evidence },
                ["criticalRuleChecks"] = new JsonObject { ["type"] = "array", ["minItems"] = criticalRules.Count, ["maxItems"] = criticalRules.Count, ["items"] = rule }
            },
            ["required"] = new JsonArray("feedback", "evidence", "criticalRuleChecks"),
            ["additionalProperties"] = false
        };
    }

    private static string ExtractOutputText(string responseJson)
    {
        var root = JsonNode.Parse(responseJson)?.AsObject() ?? throw new InvalidOperationException("OpenAI returned invalid JSON.");
        if (root["output_text"]?.GetValue<string>() is { Length: > 0 } directOutput) return directOutput;
        var text = root["output"]?.AsArray()
            .OfType<JsonObject>()
            .SelectMany(item => item["content"]?.AsArray().OfType<JsonObject>() ?? [])
            .FirstOrDefault(content => content["type"]?.GetValue<string>() == "output_text")?["text"]?.GetValue<string>();
        return string.IsNullOrWhiteSpace(text) ? throw new InvalidOperationException("OpenAI response did not contain structured output text.") : text;
    }

    private static AssessmentResult ParseAndValidateAssessment(string output, JsonObject state)
    {
        var assessment = JsonNode.Parse(output)?.AsObject() ?? throw new InvalidOperationException("OpenAI output was not an assessment object.");
        var evaluation = state["evaluation"]?.AsObject() ?? throw new InvalidOperationException("State has no evaluation definition.");
        var expectedMeasurements = evaluation["measurements"]?.AsArray().OfType<JsonObject>().Select(item => item["measurementId"]?.GetValue<string>() ?? "").Order().ToArray() ?? [];
        var expectedRules = evaluation["criticalRules"]?.AsArray().OfType<JsonObject>().Select(item => item["id"]?.GetValue<string>() ?? "").Order().ToArray() ?? [];
        var evidence = assessment["evidence"]?.AsArray().OfType<JsonObject>().Select(item => new AssessmentEvidence(
            item["measurementId"]?.GetValue<string>() ?? "",
            item["met"]?.GetValue<bool>() ?? false,
            string.IsNullOrWhiteSpace(item["excerpt"]?.GetValue<string>()) ? null : item["excerpt"]!.GetValue<string>(),
            item["scoreOutOfTen"]?.GetValue<int?>() ?? 0)).ToList()
            ?? throw new InvalidOperationException("Assessment evidence is missing.");
        var checks = assessment["criticalRuleChecks"]?.AsArray().OfType<JsonObject>().Select(item => new CriticalRuleCheck(
            item["ruleId"]?.GetValue<string>() ?? "",
            item["passed"]?.GetValue<bool>() ?? false,
            item["message"]?.GetValue<string>() ?? "")).ToList()
            ?? throw new InvalidOperationException("Critical-rule checks are missing.");
        var feedback = assessment["feedback"]?.GetValue<string>() ?? "";

        if (evidence.Any(item => item.ScoreOutOfTen is < 0 or > 10 || item.Met != (item.ScoreOutOfTen >= 7)) || string.IsNullOrWhiteSpace(feedback)) throw new InvalidOperationException("Assessment score or feedback is invalid.");
        if (!evidence.Select(item => item.MeasurementId).Order().SequenceEqual(expectedMeasurements)) throw new InvalidOperationException("Assessment evidence does not exactly match the state rubric.");
        if (!checks.Select(item => item.RuleId).Order().SequenceEqual(expectedRules)) throw new InvalidOperationException("Critical-rule checks do not exactly match the state rubric.");
        return new AssessmentResult(AssessmentScoring.CalculateOverallScore(state, evidence), evidence, checks, feedback);
    }
}
