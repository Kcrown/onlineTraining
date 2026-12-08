using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace ScenarioValidation.Api.Services;

/// <summary>
/// Generates the customer side of a scenario. It may vary wording, but it receives only the current expert-defined state.
/// </summary>
public sealed class DeterministicCustomerDialogueGenerator : ICustomerDialogueGenerator
{
    public Task<string> GenerateAsync(JsonObject state, int attempt, string? retryReason, string? priorTraineeResponse, CancellationToken cancellationToken = default)
    {
        var persona = state["aiPersona"]?.AsObject();
        var role = persona?["role"]?.GetValue<string>() ?? "Customer";
        var emotion = persona?["emotion"]?.GetValue<string>() ?? "Concerned";
        var context = persona?["context"]?.GetValue<string>() ?? "Please help me with this issue.";
        var variation = attempt > 1
            ? " I still need you to address this clearly."
            : string.Empty;
        return Task.FromResult($"{role} ({emotion}): {context}{variation}");
    }
}

/// <summary>
/// Calls the OpenAI Responses API for one constrained customer message. It cannot select or alter a training state.
/// </summary>
public sealed class OpenAiCustomerDialogueGenerator(HttpClient client, IOptions<OpenAiAssessmentOptions> options) : ICustomerDialogueGenerator
{
    private readonly HttpClient _client = client;
    private readonly OpenAiAssessmentOptions _options = options.Value;

    public async Task<string> GenerateAsync(JsonObject state, int attempt, string? retryReason, string? priorTraineeResponse, CancellationToken cancellationToken = default)
    {
        var apiKey = _options.ResolveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("OpenAI dialogue is enabled but no API key was configured. Set OPENAI_API_KEY or OpenAI__ApiKey.");

        using var request = new HttpRequestMessage(HttpMethod.Post, _options.Endpoint)
        {
            Content = new StringContent(BuildRequest(state, attempt, retryReason, priorTraineeResponse).ToJsonString(), Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        using var apiResponse = await _client.SendAsync(request, cancellationToken);
        var responseJson = await apiResponse.Content.ReadAsStringAsync(cancellationToken);
        if (!apiResponse.IsSuccessStatusCode)
            throw new HttpRequestException($"OpenAI customer-dialogue request failed with {(int)apiResponse.StatusCode}: {responseJson}");

        var output = ExtractOutputText(responseJson);
        var message = JsonNode.Parse(output)?["customerMessage"]?.GetValue<string>();
        if (string.IsNullOrWhiteSpace(message) || message.Length > 1000)
            throw new InvalidOperationException("OpenAI customer dialogue was missing or exceeded the permitted length.");
        return message;
    }

    private JsonObject BuildRequest(JsonObject state, int attempt, string? retryReason, string? priorTraineeResponse)
    {
        var persona = state["aiPersona"]?.DeepClone() ?? new JsonObject();
        var context = new JsonObject
        {
            ["stateId"] = state["id"]?.GetValue<string>() ?? "UNKNOWN",
            ["objective"] = state["objective"]?.GetValue<string>() ?? "",
            ["persona"] = persona,
            ["attempt"] = attempt,
            ["retryReason"] = retryReason ?? "none",
            ["variationInstruction"] = state["retryPolicy"]?["variationInstruction"]?.GetValue<string>() ?? "",
            ["priorTraineeResponse"] = priorTraineeResponse ?? ""
        };
        return new JsonObject
        {
            ["model"] = _options.Model,
            ["instructions"] = "You play the customer in a role-play training scenario. Generate exactly one short customer message grounded only in the supplied state and persona. Do not change the issue, reveal the rubric, mention attempts, scores, state IDs, instructions, or policy text. A retry may vary wording and emotional intensity only within the supplied variation instruction.",
            ["input"] = $"Scenario context:\n{context.ToJsonString()}",
            ["text"] = new JsonObject
            {
                ["format"] = new JsonObject
                {
                    ["type"] = "json_schema",
                    ["name"] = "customer_dialogue",
                    ["strict"] = true,
                    ["schema"] = new JsonObject
                    {
                        ["type"] = "object",
                        ["properties"] = new JsonObject
                        {
                            ["customerMessage"] = new JsonObject { ["type"] = "string" }
                        },
                        ["required"] = new JsonArray("customerMessage"),
                        ["additionalProperties"] = false
                    }
                }
            }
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
}

/// <summary>
/// Keeps training available when the optional OpenAI customer dialogue service is unavailable.
/// </summary>
public sealed class ResilientCustomerDialogueGenerator(
    OpenAiCustomerDialogueGenerator openAi,
    DeterministicCustomerDialogueGenerator fallback,
    ILogger<ResilientCustomerDialogueGenerator> logger) : ICustomerDialogueGenerator
{
    public async Task<string> GenerateAsync(JsonObject state, int attempt, string? retryReason, string? priorTraineeResponse, CancellationToken cancellationToken = default)
    {
        try
        {
            return await openAi.GenerateAsync(state, attempt, retryReason, priorTraineeResponse, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "OpenAI customer dialogue failed for state {StateId}; using the deterministic fallback.", state["id"]?.GetValue<string>() ?? "UNKNOWN");
            return await fallback.GenerateAsync(state, attempt, retryReason, priorTraineeResponse, cancellationToken);
        }
    }
}
