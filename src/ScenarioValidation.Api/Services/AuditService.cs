using System.Security.Claims;
using System.Text.Json;

namespace ScenarioValidation.Api.Services;

public sealed record AuditEvent(string EventId, DateTimeOffset OccurredAtUtc, string OrganizationId, string ActorUserId, string Action, string ResourceType, string ResourceId, string Outcome, string? MetadataJson);

public interface IAuditEventStore
{
    Task AppendAsync(AuditEvent auditEvent, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuditEvent>> ListAsync(string organizationId, int limit, CancellationToken cancellationToken = default);
}

public sealed class AuditService(IAuditEventStore store)
{
    public Task RecordAsync(ClaimsPrincipal actor, string action, string resourceType, string resourceId, string outcome, object? metadata = null, CancellationToken cancellationToken = default) =>
        store.AppendAsync(new AuditEvent(Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, actor.OrganizationId(), actor.UserId(), action, resourceType, resourceId, outcome, metadata is null ? null : JsonSerializer.Serialize(metadata)), cancellationToken);

    public Task<IReadOnlyList<AuditEvent>> ListAsync(string organizationId, int limit, CancellationToken cancellationToken = default) =>
        store.ListAsync(organizationId, Math.Clamp(limit, 1, 200), cancellationToken);
}

public sealed class FileAuditEventStore : IAuditEventStore
{
    private readonly string _directory;
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    public FileAuditEventStore(IWebHostEnvironment environment) : this(Path.Combine(environment.ContentRootPath, "audit-data")) { }
    public FileAuditEventStore(string directory) => _directory = directory;

    public async Task AppendAsync(AuditEvent auditEvent, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_directory);
        await using var stream = new FileStream(Path.Combine(_directory, $"{auditEvent.OccurredAtUtc:yyyyMMddHHmmssfffffff}-{auditEvent.EventId}.json"), FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await JsonSerializer.SerializeAsync(stream, auditEvent, Options, cancellationToken);
    }

    public async Task<IReadOnlyList<AuditEvent>> ListAsync(string organizationId, int limit, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(_directory)) return [];
        var events = new List<AuditEvent>();
        foreach (var path in Directory.EnumerateFiles(_directory, "*.json"))
        {
            await using var stream = File.OpenRead(path);
            var auditEvent = await JsonSerializer.DeserializeAsync<AuditEvent>(stream, Options, cancellationToken);
            if (auditEvent?.OrganizationId == organizationId) events.Add(auditEvent);
        }
        return events.OrderByDescending(item => item.OccurredAtUtc).Take(limit).ToList();
    }
}
