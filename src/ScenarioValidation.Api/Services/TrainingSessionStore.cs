using System.Text.Json;
using System.Text.Json.Nodes;

namespace ScenarioValidation.Api.Services;

public sealed record PersistedTrainingSession(
    string SessionId,
    string TraineeId,
    JsonObject Definition,
    string CurrentStateId,
    int Attempt,
    string Status,
    int? LatestScore,
    string? Feedback,
    AssessmentResult? LatestAssessment,
    IReadOnlyList<TrainingInteraction>? Interactions,
    string? CustomerMessage = null,
    TrainerReview? TrainerReview = null,
    string OrganizationId = "ORG_DEMO",
    DateTimeOffset? StartedAtUtc = null,
    DateTimeOffset? CompletedAtUtc = null,
    CompletedSessionReport? CompletedReport = null,
    IReadOnlyList<LearningGap>? LearningGaps = null);

public interface ITrainingSessionStore
{
    Task SaveAsync(PersistedTrainingSession session, CancellationToken cancellationToken = default);
    Task<PersistedTrainingSession?> GetAsync(string sessionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PersistedTrainingSession>> ListAsync(CancellationToken cancellationToken = default);
}

public interface IPublishedScenarioStore
{
    Task<bool> CreateAsync(string scenarioId, string version, JsonObject definition, CancellationToken cancellationToken = default);
    Task<JsonNode?> GetAsync(string scenarioId, string version, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JsonObject>> ListAsync(CancellationToken cancellationToken = default);
}

public sealed class FilePublishedScenarioStore : IPublishedScenarioStore
{
    private readonly string _directory;

    public FilePublishedScenarioStore(IWebHostEnvironment environment)
        : this(Path.Combine(environment.ContentRootPath, "published-scenarios")) { }

    public FilePublishedScenarioStore(string directory) => _directory = directory;

    public async Task<bool> CreateAsync(string scenarioId, string version, JsonObject definition, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_directory);
        var path = GetPath(scenarioId, version);
        try
        {
            await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await JsonSerializer.SerializeAsync(stream, definition, cancellationToken: cancellationToken);
            return true;
        }
        catch (IOException) when (File.Exists(path))
        {
            return false;
        }
    }

    public async Task<JsonNode?> GetAsync(string scenarioId, string version, CancellationToken cancellationToken = default)
    {
        var path = GetPath(scenarioId, version);
        if (!File.Exists(path)) return null;
        await using var stream = File.OpenRead(path);
        return await JsonNode.ParseAsync(stream, cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<JsonObject>> ListAsync(CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(_directory)) return [];
        var scenarios = new List<JsonObject>();
        foreach (var path in Directory.EnumerateFiles(_directory, "*.json"))
        {
            await using var stream = File.OpenRead(path);
            if (await JsonNode.ParseAsync(stream, cancellationToken: cancellationToken) is JsonObject scenario)
                scenarios.Add(scenario);
        }
        return scenarios;
    }

    private string GetPath(string scenarioId, string version) => Path.Combine(_directory, $"{scenarioId}.{version}.json");
}

public sealed class FileTrainingSessionStore : ITrainingSessionStore
{
    private readonly string _directory;
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public FileTrainingSessionStore(IWebHostEnvironment environment)
        : this(Path.Combine(environment.ContentRootPath, "session-data")) { }

    public FileTrainingSessionStore(string directory) => _directory = directory;

    public async Task SaveAsync(PersistedTrainingSession session, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_directory);
        var path = GetPath(session.SessionId);
        var temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";
        await using (var stream = File.Create(temporaryPath))
        {
            await JsonSerializer.SerializeAsync(stream, session, Options, cancellationToken);
        }
        File.Move(temporaryPath, path, overwrite: true);
    }

    public async Task<PersistedTrainingSession?> GetAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var path = GetPath(sessionId);
        if (!File.Exists(path)) return null;
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<PersistedTrainingSession>(stream, Options, cancellationToken);
    }

    public async Task<IReadOnlyList<PersistedTrainingSession>> ListAsync(CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(_directory)) return [];
        var sessions = new List<PersistedTrainingSession>();
        foreach (var path in Directory.EnumerateFiles(_directory, "*.json"))
        {
            await using var stream = File.OpenRead(path);
            var session = await JsonSerializer.DeserializeAsync<PersistedTrainingSession>(stream, Options, cancellationToken);
            if (session is not null) sessions.Add(session);
        }
        return sessions;
    }

    private string GetPath(string sessionId) => Path.Combine(_directory, $"{sessionId}.json");
}
