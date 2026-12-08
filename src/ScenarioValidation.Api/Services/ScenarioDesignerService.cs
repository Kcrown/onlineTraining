using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ScenarioValidation.Api.Services;

public sealed record CreateScenarioDraftRequest(string DraftId, JsonObject Definition);
public sealed record UpdateScenarioDraftRequest(JsonObject Definition);
public sealed record CloneScenarioDraftRequest(string DraftId, string? SourceDraftId, string? SourceScenarioId, string? SourceVersion, string ScenarioId, string ScenarioName, string Version);
public sealed record ScenarioDraft(string DraftId, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, JsonObject Definition);
public sealed record ScenarioDraftView(string DraftId, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, JsonObject Definition, ValidationResponse Validation);
public sealed record ScenarioDraftSummary(string DraftId, DateTimeOffset UpdatedAtUtc, string? ScenarioId, string? ScenarioName, string? Version, bool IsValid, int ErrorCount, int WarningCount);
public sealed record ScenarioPreviewTransition(string TransitionId, string ToStateId, string ConditionType, int? MinimumScore);
public sealed record ScenarioPreview(string DraftId, string StartStateId, JsonObject StartState, IReadOnlyList<ScenarioPreviewTransition> OutgoingTransitions);
public sealed record ScenarioPreviewResponse(bool IsValid, ValidationResponse Validation, ScenarioPreview? Preview);

public interface IScenarioDraftStore
{
    Task<bool> CreateAsync(ScenarioDraft draft, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ScenarioDraft>> ListAsync(CancellationToken cancellationToken = default);
    Task<ScenarioDraft?> GetAsync(string draftId, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(string draftId, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(ScenarioDraft draft, CancellationToken cancellationToken = default);
}

public sealed class FileScenarioDraftStore : IScenarioDraftStore
{
    private static readonly Regex DraftIdPattern = new("^[A-Za-z0-9_-]{1,100}$", RegexOptions.Compiled);
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly string _directory;

    public FileScenarioDraftStore(IWebHostEnvironment environment)
        : this(Path.Combine(environment.ContentRootPath, "draft-scenarios")) { }

    public FileScenarioDraftStore(string directory) => _directory = directory;

    public async Task<bool> CreateAsync(ScenarioDraft draft, CancellationToken cancellationToken = default)
    {
        var path = GetPath(draft.DraftId);
        Directory.CreateDirectory(_directory);
        try
        {
            await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await JsonSerializer.SerializeAsync(stream, draft, Options, cancellationToken);
            return true;
        }
        catch (IOException) when (File.Exists(path))
        {
            return false;
        }
    }

    public async Task<ScenarioDraft?> GetAsync(string draftId, CancellationToken cancellationToken = default)
    {
        var path = GetPath(draftId);
        if (!File.Exists(path)) return null;
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<ScenarioDraft>(stream, Options, cancellationToken);
    }

    public Task<bool> DeleteAsync(string draftId, CancellationToken cancellationToken = default)
    {
        var path = GetPath(draftId);
        if (!File.Exists(path)) return Task.FromResult(false);
        File.Delete(path);
        return Task.FromResult(true);
    }

    public async Task<IReadOnlyList<ScenarioDraft>> ListAsync(CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(_directory)) return [];
        var drafts = new List<ScenarioDraft>();
        foreach (var path in Directory.EnumerateFiles(_directory, "*.json"))
        {
            await using var stream = File.OpenRead(path);
            var draft = await JsonSerializer.DeserializeAsync<ScenarioDraft>(stream, Options, cancellationToken);
            if (draft is not null) drafts.Add(draft);
        }
        return drafts.OrderByDescending(item => item.UpdatedAtUtc).ToList();
    }

    public async Task<bool> UpdateAsync(ScenarioDraft draft, CancellationToken cancellationToken = default)
    {
        var path = GetPath(draft.DraftId);
        if (!File.Exists(path)) return false;
        var temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";
        await using (var stream = File.Create(temporaryPath))
        {
            await JsonSerializer.SerializeAsync(stream, draft, Options, cancellationToken);
        }
        File.Move(temporaryPath, path, overwrite: true);
        return true;
    }

    private string GetPath(string draftId)
    {
        if (!DraftIdPattern.IsMatch(draftId)) throw new ArgumentException("Draft ID must use only letters, digits, underscores or hyphens and be no longer than 100 characters.", nameof(draftId));
        return Path.Combine(_directory, $"{draftId}.json");
    }
}

public sealed class ScenarioDesignerService(ScenarioValidator validator, IScenarioDraftStore drafts, ScenarioPublisher publisher)
{
    private readonly ScenarioValidator _validator = validator;
    private readonly IScenarioDraftStore _drafts = drafts;
    private readonly ScenarioPublisher _publisher = publisher;

    public async Task<ScenarioDraftView?> CreateAsync(CreateScenarioDraftRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(request.DraftId);
        ArgumentNullException.ThrowIfNull(request.Definition);
        var now = DateTimeOffset.UtcNow;
        var draft = new ScenarioDraft(request.DraftId, now, now, request.Definition.DeepClone().AsObject());
        return await _drafts.CreateAsync(draft, cancellationToken) ? ToView(draft) : null;
    }

    public async Task<ScenarioDraftView?> GetAsync(string draftId, CancellationToken cancellationToken = default)
    {
        var draft = await _drafts.GetAsync(draftId, cancellationToken);
        return draft is null ? null : ToView(draft);
    }

    public async Task<IReadOnlyList<ScenarioDraftSummary>> ListAsync(CancellationToken cancellationToken = default)
    {
        var drafts = await _drafts.ListAsync(cancellationToken);
        return drafts.OrderByDescending(item => item.UpdatedAtUtc).Select(ToSummary).ToList();
    }

    public async Task<ScenarioDraftView?> UpdateAsync(string draftId, UpdateScenarioDraftRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request.Definition);
        var existing = await _drafts.GetAsync(draftId, cancellationToken);
        if (existing is null)
        {
            var now = DateTimeOffset.UtcNow;
            var created = new ScenarioDraft(draftId, now, now, request.Definition.DeepClone().AsObject());
            return await _drafts.CreateAsync(created, cancellationToken) ? ToView(created) : null;
        }
        var replacement = existing with
        {
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            Definition = request.Definition.DeepClone().AsObject()
        };
        return await _drafts.UpdateAsync(replacement, cancellationToken) ? ToView(replacement) : null;
    }

    public async Task<ScenarioDraftView?> CloneAsync(CloneScenarioDraftRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(request.DraftId);
        JsonObject? source = null;
        if (!string.IsNullOrWhiteSpace(request.SourceDraftId))
            source = (await _drafts.GetAsync(request.SourceDraftId, cancellationToken))?.Definition;
        else if (!string.IsNullOrWhiteSpace(request.SourceScenarioId) && !string.IsNullOrWhiteSpace(request.SourceVersion))
            source = (await _publisher.GetPublishedAsync(request.SourceScenarioId, request.SourceVersion, cancellationToken)) as JsonObject;
        if (source is null) return null;

        var definition = source.DeepClone().AsObject();
        definition.Remove("editor");
        var scenario = definition["scenario"]?.AsObject() ?? throw new ArgumentException("The source scenario is invalid.");
        scenario["id"] = request.ScenarioId;
        scenario["name"] = request.ScenarioName;
        scenario["version"] = request.Version;
        scenario["status"] = "draft";
        scenario.Remove("publishedAtUtc");
        return await CreateAsync(new(request.DraftId, definition), cancellationToken);
    }

    public Task<bool> DeleteAsync(string draftId, CancellationToken cancellationToken = default) => _drafts.DeleteAsync(draftId, cancellationToken);

    public async Task<ScenarioPreviewResponse?> PreviewAsync(string draftId, CancellationToken cancellationToken = default)
    {
        var draft = await _drafts.GetAsync(draftId, cancellationToken);
        if (draft is null) return null;
        var validation = _validator.Validate(draft.Definition);
        if (!validation.IsValid) return new(false, validation, null);

        var startStateId = draft.Definition["scenario"]!["startStateId"]!.GetValue<string>();
        var state = draft.Definition["states"]!.AsArray().OfType<JsonObject>().Single(item => item["id"]?.GetValue<string>() == startStateId);
        var transitions = draft.Definition["transitions"]!.AsArray().OfType<JsonObject>()
            .Where(item => item["fromStateId"]?.GetValue<string>() == startStateId)
            .Select(item => new ScenarioPreviewTransition(
                item["id"]?.GetValue<string>() ?? "UNKNOWN",
                item["toStateId"]?.GetValue<string>() ?? "UNKNOWN",
                item["condition"]?["type"]?.GetValue<string>() ?? "UNKNOWN",
                item["condition"]?["minimumScore"]?.GetValue<int?>()))
            .ToList();
        return new(true, validation, new ScenarioPreview(draft.DraftId, startStateId, state.DeepClone().AsObject(), transitions));
    }

    public async Task<PublishResponse?> PublishAsync(string draftId, CancellationToken cancellationToken = default)
    {
        var draft = await _drafts.GetAsync(draftId, cancellationToken);
        if (draft is null) return null;
        var definition = draft.Definition.DeepClone().AsObject();
        definition.Remove("editor");
        return await _publisher.PublishAsync(definition, cancellationToken);
    }

    private ScenarioDraftView ToView(ScenarioDraft draft) => new(
        draft.DraftId,
        draft.CreatedAtUtc,
        draft.UpdatedAtUtc,
        draft.Definition.DeepClone().AsObject(),
        _validator.Validate(draft.Definition));

    private ScenarioDraftSummary ToSummary(ScenarioDraft draft)
    {
        var validation = _validator.Validate(draft.Definition);
        var scenario = draft.Definition["scenario"]?.AsObject();
        return new(draft.DraftId, draft.UpdatedAtUtc,
            scenario?["id"]?.GetValue<string>(),
            scenario?["name"]?.GetValue<string>(),
            scenario?["version"]?.GetValue<string>(),
            validation.IsValid, validation.Errors.Count, validation.Warnings.Count);
    }
}
