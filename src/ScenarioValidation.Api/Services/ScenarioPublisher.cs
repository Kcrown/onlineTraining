using System.Text.Json.Nodes;

namespace ScenarioValidation.Api.Services;

public enum PublishStatus { Published, ValidationFailed, AlreadyPublished }

public sealed record PublishResponse(
    PublishStatus Status,
    string? ScenarioId,
    string? Version,
    IReadOnlyList<ValidationIssue> Errors,
    IReadOnlyList<ValidationIssue> Warnings);

public sealed record PublishedScenarioSummary(
    string ScenarioId,
    string Name,
    string Version,
    string? Description);

public sealed class ScenarioPublisher
{
    private readonly ScenarioValidator _validator;
    private readonly IPublishedScenarioStore _store;

    public ScenarioPublisher(ScenarioValidator validator, IPublishedScenarioStore store)
    {
        _validator = validator;
        _store = store;
    }

    public ScenarioPublisher(ScenarioValidator validator, string publishedDirectory)
    {
        _validator = validator;
        _store = new FilePublishedScenarioStore(publishedDirectory);
    }

    public async Task<PublishResponse> PublishAsync(JsonNode scenario, CancellationToken cancellationToken = default)
    {
        var validation = _validator.Validate(scenario);
        if (!validation.IsValid)
            return new(PublishStatus.ValidationFailed, null, null, validation.Errors, validation.Warnings);

        var copy = scenario.DeepClone().AsObject();
        var info = copy["scenario"]!.AsObject();
        var scenarioId = info["id"]!.GetValue<string>();
        var version = info["version"]!.GetValue<string>();
        info["status"] = "published";
        info["publishedAtUtc"] = DateTimeOffset.UtcNow.ToString("O");

        if (!await _store.CreateAsync(scenarioId, version, copy, cancellationToken))
            return new(PublishStatus.AlreadyPublished, scenarioId, version, [], validation.Warnings);

        return new(PublishStatus.Published, scenarioId, version, [], validation.Warnings);
    }

    public async Task<JsonNode?> GetPublishedAsync(string scenarioId, string version, CancellationToken cancellationToken = default)
    {
        return await _store.GetAsync(scenarioId, version, cancellationToken);
    }

    public async Task<IReadOnlyList<PublishedScenarioSummary>> ListPublishedAsync(CancellationToken cancellationToken = default)
    {
        var definitions = await _store.ListAsync(cancellationToken);
        return definitions
            .Select(definition => definition["scenario"] as JsonObject)
            .Where(info => info?["id"] is not null && info["version"] is not null)
            .Select(info => new PublishedScenarioSummary(
                info!["id"]!.GetValue<string>(),
                info["name"]?.GetValue<string>() ?? info["id"]!.GetValue<string>(),
                info["version"]!.GetValue<string>(),
                info["description"]?.GetValue<string>()))
            .OrderBy(item => item.Name)
            .ThenByDescending(item => item.Version)
            .ToList();
    }
}
