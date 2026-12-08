using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ScenarioValidation.Api.Services;

public sealed class TrainingPlatformDbContext(DbContextOptions<TrainingPlatformDbContext> options) : DbContext(options)
{
    public DbSet<TrainingSessionEntity> TrainingSessions => Set<TrainingSessionEntity>();
    public DbSet<ScenarioDraftEntity> ScenarioDrafts => Set<ScenarioDraftEntity>();
    public DbSet<PublishedScenarioEntity> PublishedScenarios => Set<PublishedScenarioEntity>();
    public DbSet<AuditEventEntity> AuditEvents => Set<AuditEventEntity>();
    public DbSet<PlatformUserEntity> Users => Set<PlatformUserEntity>();
    public DbSet<OrganizationEntity> Organizations => Set<OrganizationEntity>();
    public DbSet<OrganizationMembershipEntity> OrganizationMemberships => Set<OrganizationMembershipEntity>();
    public DbSet<MembershipRoleEntity> MembershipRoles => Set<MembershipRoleEntity>();
    public DbSet<OrganizationInvitationEntity> OrganizationInvitations => Set<OrganizationInvitationEntity>();
    public DbSet<InvitationRoleEntity> InvitationRoles => Set<InvitationRoleEntity>();
    public DbSet<UserIdentityEntity> UserIdentities => Set<UserIdentityEntity>();
    public DbSet<LocalCredentialEntity> LocalCredentials => Set<LocalCredentialEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TrainingSessionEntity>(entity =>
        {
            entity.ToTable("TrainingSessions");
            entity.HasKey(item => item.SessionId);
            entity.Property(item => item.SessionId).HasMaxLength(64);
            entity.Property(item => item.TraineeId).HasMaxLength(200);
            entity.Property(item => item.OrganizationId).HasMaxLength(100);
            entity.Property(item => item.CurrentStateId).HasMaxLength(100);
            entity.Property(item => item.Status).HasMaxLength(40);
            entity.Property(item => item.DefinitionJson).HasColumnType("nvarchar(max)");
            entity.Property(item => item.InteractionsJson).HasColumnType("nvarchar(max)");
            entity.Property(item => item.LatestAssessmentJson).HasColumnType("nvarchar(max)");
            entity.Property(item => item.TrainerReviewJson).HasColumnType("nvarchar(max)");
            entity.Property(item => item.CompletedReportJson).HasColumnType("nvarchar(max)");
            entity.Property(item => item.LearningGapsJson).HasColumnType("nvarchar(max)");
            entity.HasIndex(item => new { item.OrganizationId, item.Status });
            entity.HasIndex(item => new { item.OrganizationId, item.StartedAtUtc });
        });
        modelBuilder.Entity<ScenarioDraftEntity>(entity =>
        {
            entity.ToTable("ScenarioDrafts");
            entity.HasKey(item => item.DraftId);
            entity.Property(item => item.DraftId).HasMaxLength(100);
            entity.Property(item => item.DefinitionJson).HasColumnType("nvarchar(max)");
        });
        modelBuilder.Entity<PublishedScenarioEntity>(entity =>
        {
            entity.ToTable("PublishedScenarios");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.ScenarioId).HasMaxLength(150);
            entity.Property(item => item.Version).HasMaxLength(50);
            entity.Property(item => item.DefinitionJson).HasColumnType("nvarchar(max)");
            entity.HasIndex(item => new { item.ScenarioId, item.Version }).IsUnique();
        });
        modelBuilder.Entity<AuditEventEntity>(entity =>
        {
            entity.ToTable("AuditEvents");
            entity.HasKey(item => item.EventId);
            entity.Property(item => item.EventId).HasMaxLength(64);
            entity.Property(item => item.OrganizationId).HasMaxLength(100);
            entity.Property(item => item.ActorUserId).HasMaxLength(200);
            entity.Property(item => item.Action).HasMaxLength(120);
            entity.Property(item => item.ResourceType).HasMaxLength(100);
            entity.Property(item => item.ResourceId).HasMaxLength(200);
            entity.Property(item => item.Outcome).HasMaxLength(40);
            entity.Property(item => item.MetadataJson).HasColumnType("nvarchar(max)");
            entity.HasIndex(item => new { item.OrganizationId, item.OccurredAtUtc });
        });
        modelBuilder.Entity<PlatformUserEntity>(entity =>
        {
            entity.ToTable("Users"); entity.HasKey(item => item.UserId);
            entity.Property(item => item.UserId).HasMaxLength(64); entity.Property(item => item.ExternalSubjectId).HasMaxLength(300);
            entity.Property(item => item.DisplayName).HasMaxLength(200); entity.Property(item => item.Email).HasMaxLength(320); entity.Property(item => item.Status).HasMaxLength(40);
            entity.HasIndex(item => item.ExternalSubjectId).IsUnique();
        });
        modelBuilder.Entity<OrganizationEntity>(entity =>
        {
            entity.ToTable("Organizations"); entity.HasKey(item => item.OrganizationId);
            entity.Property(item => item.OrganizationId).HasMaxLength(100); entity.Property(item => item.Name).HasMaxLength(200); entity.Property(item => item.Status).HasMaxLength(40); entity.Property(item => item.Plan).HasMaxLength(40).HasDefaultValue("Pro"); entity.Property(item => item.ContactEmail).HasMaxLength(320); entity.Property(item => item.ContactPhone).HasMaxLength(80);
        });
        modelBuilder.Entity<OrganizationMembershipEntity>(entity =>
        {
            entity.ToTable("OrganizationMemberships"); entity.HasKey(item => item.MembershipId);
            entity.Property(item => item.MembershipId).HasMaxLength(64); entity.Property(item => item.OrganizationId).HasMaxLength(100); entity.Property(item => item.UserId).HasMaxLength(64); entity.Property(item => item.Status).HasMaxLength(40);
            entity.HasIndex(item => new { item.OrganizationId, item.UserId }).IsUnique();
            entity.HasOne(item => item.Organization).WithMany().HasForeignKey(item => item.OrganizationId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(item => item.User).WithMany().HasForeignKey(item => item.UserId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<MembershipRoleEntity>(entity =>
        {
            entity.ToTable("MembershipRoles"); entity.HasKey(item => new { item.MembershipId, item.Role });
            entity.Property(item => item.MembershipId).HasMaxLength(64); entity.Property(item => item.Role).HasMaxLength(40);
            entity.HasOne(item => item.Membership).WithMany(item => item.Roles).HasForeignKey(item => item.MembershipId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<OrganizationInvitationEntity>(entity =>
        {
            entity.ToTable("OrganizationInvitations"); entity.HasKey(item => item.InvitationId);
            entity.Property(item => item.InvitationId).HasMaxLength(64); entity.Property(item => item.OrganizationId).HasMaxLength(100); entity.Property(item => item.Email).HasMaxLength(320); entity.Property(item => item.TokenHash).HasMaxLength(128); entity.Property(item => item.Status).HasMaxLength(40);
            entity.HasIndex(item => new { item.OrganizationId, item.Email, item.Status });
            entity.HasOne(item => item.Organization).WithMany().HasForeignKey(item => item.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<InvitationRoleEntity>(entity =>
        {
            entity.ToTable("InvitationRoles"); entity.HasKey(item => new { item.InvitationId, item.Role });
            entity.Property(item => item.InvitationId).HasMaxLength(64); entity.Property(item => item.Role).HasMaxLength(40);
            entity.HasOne(item => item.Invitation).WithMany(item => item.Roles).HasForeignKey(item => item.InvitationId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<UserIdentityEntity>(entity =>
        {
            entity.ToTable("UserIdentities"); entity.HasKey(item => item.IdentityId);
            entity.Property(item => item.IdentityId).HasMaxLength(64); entity.Property(item => item.UserId).HasMaxLength(64); entity.Property(item => item.Provider).HasMaxLength(40); entity.Property(item => item.Subject).HasMaxLength(300); entity.Property(item => item.Status).HasMaxLength(40);
            entity.HasIndex(item => new { item.Provider, item.Subject }).IsUnique();
            entity.HasOne(item => item.User).WithMany().HasForeignKey(item => item.UserId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<LocalCredentialEntity>(entity =>
        {
            entity.ToTable("LocalCredentials"); entity.HasKey(item => item.IdentityId);
            entity.Property(item => item.IdentityId).HasMaxLength(64); entity.Property(item => item.Username).HasMaxLength(200); entity.Property(item => item.PasswordHash).HasMaxLength(1000); entity.Property(item => item.MfaState).HasMaxLength(40);
            entity.HasIndex(item => item.Username).IsUnique();
            entity.HasOne(item => item.Identity).WithOne().HasForeignKey<LocalCredentialEntity>(item => item.IdentityId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}

public sealed class TrainingSessionEntity
{
    public string SessionId { get; set; } = null!;
    public string TraineeId { get; set; } = null!;
    public string OrganizationId { get; set; } = null!;
    public string CurrentStateId { get; set; } = null!;
    public int Attempt { get; set; }
    public string Status { get; set; } = null!;
    public int? LatestScore { get; set; }
    public string? Feedback { get; set; }
    public string DefinitionJson { get; set; } = null!;
    public string? LatestAssessmentJson { get; set; }
    public string InteractionsJson { get; set; } = "[]";
    public string? CustomerMessage { get; set; }
    public string? TrainerReviewJson { get; set; }
    public string? CompletedReportJson { get; set; }
    public string LearningGapsJson { get; set; } = "[]";
    public DateTimeOffset? StartedAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
}

public sealed class ScenarioDraftEntity
{
    public string DraftId { get; set; } = null!;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public string DefinitionJson { get; set; } = null!;
}

public sealed class PublishedScenarioEntity
{
    public int Id { get; set; }
    public string ScenarioId { get; set; } = null!;
    public string Version { get; set; } = null!;
    public DateTimeOffset PublishedAtUtc { get; set; }
    public string DefinitionJson { get; set; } = null!;
}

public sealed class AuditEventEntity
{
    public string EventId { get; set; } = null!;
    public DateTimeOffset OccurredAtUtc { get; set; }
    public string OrganizationId { get; set; } = null!;
    public string ActorUserId { get; set; } = null!;
    public string Action { get; set; } = null!;
    public string ResourceType { get; set; } = null!;
    public string ResourceId { get; set; } = null!;
    public string Outcome { get; set; } = null!;
    public string? MetadataJson { get; set; }
}

public sealed class PlatformUserEntity { public string UserId { get; set; } = null!; public string ExternalSubjectId { get; set; } = null!; public string DisplayName { get; set; } = null!; public string Email { get; set; } = null!; public string Status { get; set; } = null!; }
public sealed class OrganizationEntity { public string OrganizationId { get; set; } = null!; public string Name { get; set; } = null!; public string Status { get; set; } = null!; public string Plan { get; set; } = "Pro"; public string? ContactEmail { get; set; } public string? ContactPhone { get; set; } }
public sealed class OrganizationMembershipEntity { public string MembershipId { get; set; } = null!; public string OrganizationId { get; set; } = null!; public string UserId { get; set; } = null!; public string Status { get; set; } = null!; public PlatformUserEntity User { get; set; } = null!; public OrganizationEntity Organization { get; set; } = null!; public List<MembershipRoleEntity> Roles { get; set; } = []; }
public sealed class MembershipRoleEntity { public string MembershipId { get; set; } = null!; public string Role { get; set; } = null!; public OrganizationMembershipEntity Membership { get; set; } = null!; }
public sealed class OrganizationInvitationEntity { public string InvitationId { get; set; } = null!; public string OrganizationId { get; set; } = null!; public string Email { get; set; } = null!; public string TokenHash { get; set; } = null!; public DateTimeOffset ExpiresAtUtc { get; set; } public string Status { get; set; } = null!; public OrganizationEntity Organization { get; set; } = null!; public List<InvitationRoleEntity> Roles { get; set; } = []; }
public sealed class InvitationRoleEntity { public string InvitationId { get; set; } = null!; public string Role { get; set; } = null!; public OrganizationInvitationEntity Invitation { get; set; } = null!; }
public sealed class UserIdentityEntity { public string IdentityId { get; set; } = null!; public string UserId { get; set; } = null!; public string Provider { get; set; } = null!; public string Subject { get; set; } = null!; public string Status { get; set; } = null!; public PlatformUserEntity User { get; set; } = null!; }
public sealed class LocalCredentialEntity { public string IdentityId { get; set; } = null!; public string Username { get; set; } = null!; public string PasswordHash { get; set; } = null!; public DateTimeOffset PasswordChangedAtUtc { get; set; } public string MfaState { get; set; } = "not_configured"; public UserIdentityEntity Identity { get; set; } = null!; }

public sealed class SqlServerDatabaseMigrationService(IDbContextFactory<TrainingPlatformDbContext> factory, IConfiguration configuration) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        await db.Database.MigrateAsync(cancellationToken);
        var bootstrap = configuration.GetSection("IdentityBootstrap").Get<IdentityBootstrapOptions>();
        if (bootstrap is not { Enabled: true } || await db.Organizations.AnyAsync(cancellationToken)) return;
        if (string.IsNullOrWhiteSpace(bootstrap.OrganizationId) || string.IsNullOrWhiteSpace(bootstrap.OrganizationName) || string.IsNullOrWhiteSpace(bootstrap.ExternalSubjectId) || string.IsNullOrWhiteSpace(bootstrap.Email))
            throw new InvalidOperationException("IdentityBootstrap requires organization and initial administrator details when enabled.");
        var user = new PlatformUserEntity { UserId = Guid.NewGuid().ToString("N"), ExternalSubjectId = bootstrap.ExternalSubjectId, DisplayName = string.IsNullOrWhiteSpace(bootstrap.DisplayName) ? bootstrap.Email : bootstrap.DisplayName, Email = bootstrap.Email, Status = "active" };
        var membership = new OrganizationMembershipEntity { MembershipId = Guid.NewGuid().ToString("N"), OrganizationId = bootstrap.OrganizationId, UserId = user.UserId, Status = "active", User = user };
        membership.Roles.Add(new MembershipRoleEntity { Role = TrainingRoles.Admin });
        db.Organizations.Add(new OrganizationEntity { OrganizationId = bootstrap.OrganizationId, Name = bootstrap.OrganizationName, Status = "active", Plan = "Pro" });
        db.Users.Add(user); db.OrganizationMemberships.Add(membership);
        if (!string.IsNullOrWhiteSpace(bootstrap.LocalUsername))
        {
            if (string.IsNullOrWhiteSpace(bootstrap.LocalPassword) || bootstrap.LocalPassword.Length < 12) throw new InvalidOperationException("IdentityBootstrap:LocalPassword must be at least 12 characters when LocalUsername is supplied.");
            var identity = new UserIdentityEntity { IdentityId = Guid.NewGuid().ToString("N"), UserId = user.UserId, Provider = "LocalPassword", Subject = bootstrap.LocalUsername.Trim(), Status = "active", User = user };
            db.UserIdentities.Add(identity);
            db.LocalCredentials.Add(new LocalCredentialEntity { IdentityId = identity.IdentityId, Username = bootstrap.LocalUsername.Trim(), PasswordHash = new PasswordHasher<PlatformUserEntity>().HashPassword(user, bootstrap.LocalPassword), PasswordChangedAtUtc = DateTimeOffset.UtcNow, Identity = identity });
        }
        await db.SaveChangesAsync(cancellationToken);
    }
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

public sealed class IdentityBootstrapOptions
{
    public bool Enabled { get; set; }
    public string? OrganizationId { get; set; }
    public string? OrganizationName { get; set; }
    public string? ExternalSubjectId { get; set; }
    public string? DisplayName { get; set; }
    public string? Email { get; set; }
    public string? LocalUsername { get; set; }
    public string? LocalPassword { get; set; }
}

public sealed class SqlServerTrainingSessionStore(IDbContextFactory<TrainingPlatformDbContext> factory) : ITrainingSessionStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task SaveAsync(PersistedTrainingSession session, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var entity = await db.TrainingSessions.SingleOrDefaultAsync(item => item.SessionId == session.SessionId, cancellationToken);
        if (entity is null)
        {
            entity = new TrainingSessionEntity { SessionId = session.SessionId };
            db.TrainingSessions.Add(entity);
        }
        Write(entity, session);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<PersistedTrainingSession?> GetAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var entity = await db.TrainingSessions.AsNoTracking().SingleOrDefaultAsync(item => item.SessionId == sessionId, cancellationToken);
        return entity is null ? null : Read(entity);
    }

    public async Task<IReadOnlyList<PersistedTrainingSession>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var entities = await db.TrainingSessions.AsNoTracking().ToListAsync(cancellationToken);
        return entities.Select(Read).ToList();
    }

    private static void Write(TrainingSessionEntity entity, PersistedTrainingSession source)
    {
        entity.TraineeId = source.TraineeId;
        entity.OrganizationId = source.OrganizationId;
        entity.CurrentStateId = source.CurrentStateId;
        entity.Attempt = source.Attempt;
        entity.Status = source.Status;
        entity.LatestScore = source.LatestScore;
        entity.Feedback = source.Feedback;
        entity.DefinitionJson = source.Definition.ToJsonString(JsonOptions);
        entity.LatestAssessmentJson = Serialize(source.LatestAssessment);
        entity.InteractionsJson = JsonSerializer.Serialize(source.Interactions ?? [], JsonOptions);
        entity.CustomerMessage = source.CustomerMessage;
        entity.TrainerReviewJson = Serialize(source.TrainerReview);
        entity.StartedAtUtc = source.StartedAtUtc;
        entity.CompletedAtUtc = source.CompletedAtUtc;
        entity.CompletedReportJson = Serialize(source.CompletedReport);
        entity.LearningGapsJson = JsonSerializer.Serialize(source.LearningGaps ?? [], JsonOptions);
    }

    private static PersistedTrainingSession Read(TrainingSessionEntity source) => new(
        source.SessionId, source.TraineeId, ParseObject(source.DefinitionJson), source.CurrentStateId, source.Attempt, source.Status,
        source.LatestScore, source.Feedback, Deserialize<AssessmentResult>(source.LatestAssessmentJson),
        Deserialize<List<TrainingInteraction>>(source.InteractionsJson) ?? [], source.CustomerMessage,
        Deserialize<TrainerReview>(source.TrainerReviewJson), source.OrganizationId, source.StartedAtUtc, source.CompletedAtUtc,
        Deserialize<CompletedSessionReport>(source.CompletedReportJson),
        Deserialize<List<LearningGap>>(source.LearningGapsJson) ?? []);

    private static JsonObject ParseObject(string value) => JsonNode.Parse(value)?.AsObject() ?? throw new InvalidOperationException("Stored scenario definition is invalid JSON.");
    private static string? Serialize<T>(T value) => value is null ? null : JsonSerializer.Serialize(value, JsonOptions);
    private static T? Deserialize<T>(string? value) => string.IsNullOrWhiteSpace(value) ? default : JsonSerializer.Deserialize<T>(value, JsonOptions);
}

public sealed class SqlServerScenarioDraftStore(IDbContextFactory<TrainingPlatformDbContext> factory) : IScenarioDraftStore
{
    public async Task<bool> CreateAsync(ScenarioDraft draft, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        if (await db.ScenarioDrafts.AnyAsync(item => item.DraftId == draft.DraftId, cancellationToken)) return false;
        db.ScenarioDrafts.Add(new ScenarioDraftEntity { DraftId = draft.DraftId, CreatedAtUtc = draft.CreatedAtUtc, UpdatedAtUtc = draft.UpdatedAtUtc, DefinitionJson = draft.Definition.ToJsonString() });
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<ScenarioDraft>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var entities = await db.ScenarioDrafts.AsNoTracking().OrderByDescending(item => item.UpdatedAtUtc).ToListAsync(cancellationToken);
        return entities.Select(ToModel).ToList();
    }

    public async Task<ScenarioDraft?> GetAsync(string draftId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var entity = await db.ScenarioDrafts.AsNoTracking().SingleOrDefaultAsync(item => item.DraftId == draftId, cancellationToken);
        return entity is null ? null : ToModel(entity);
    }

    public async Task<bool> DeleteAsync(string draftId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var entity = await db.ScenarioDrafts.SingleOrDefaultAsync(item => item.DraftId == draftId, cancellationToken);
        if (entity is null) return false;
        db.ScenarioDrafts.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> UpdateAsync(ScenarioDraft draft, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var entity = await db.ScenarioDrafts.SingleOrDefaultAsync(item => item.DraftId == draft.DraftId, cancellationToken);
        if (entity is null) return false;
        entity.UpdatedAtUtc = draft.UpdatedAtUtc;
        entity.DefinitionJson = draft.Definition.ToJsonString();
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static ScenarioDraft ToModel(ScenarioDraftEntity entity) => new(entity.DraftId, entity.CreatedAtUtc, entity.UpdatedAtUtc, JsonNode.Parse(entity.DefinitionJson)!.AsObject());
}

public sealed class SqlServerPublishedScenarioStore(IDbContextFactory<TrainingPlatformDbContext> factory) : IPublishedScenarioStore
{
    public async Task<bool> CreateAsync(string scenarioId, string version, JsonObject definition, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        if (await db.PublishedScenarios.AnyAsync(item => item.ScenarioId == scenarioId && item.Version == version, cancellationToken)) return false;
        db.PublishedScenarios.Add(new PublishedScenarioEntity { ScenarioId = scenarioId, Version = version, PublishedAtUtc = DateTimeOffset.UtcNow, DefinitionJson = definition.ToJsonString() });
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<JsonNode?> GetAsync(string scenarioId, string version, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var content = await db.PublishedScenarios.AsNoTracking().Where(item => item.ScenarioId == scenarioId && item.Version == version).Select(item => item.DefinitionJson).SingleOrDefaultAsync(cancellationToken);
        return content is null ? null : JsonNode.Parse(content);
    }

    public async Task<IReadOnlyList<JsonObject>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var definitions = await db.PublishedScenarios
            .AsNoTracking()
            .OrderBy(item => item.ScenarioId)
            .ThenByDescending(item => item.Version)
            .Select(item => item.DefinitionJson)
            .ToListAsync(cancellationToken);
        return definitions
            .Select(content => JsonNode.Parse(content))
            .OfType<JsonObject>()
            .ToList();
    }
}

public sealed class SqlServerAuditEventStore(IDbContextFactory<TrainingPlatformDbContext> factory) : IAuditEventStore
{
    public async Task AppendAsync(AuditEvent auditEvent, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        db.AuditEvents.Add(new AuditEventEntity { EventId = auditEvent.EventId, OccurredAtUtc = auditEvent.OccurredAtUtc, OrganizationId = auditEvent.OrganizationId, ActorUserId = auditEvent.ActorUserId, Action = auditEvent.Action, ResourceType = auditEvent.ResourceType, ResourceId = auditEvent.ResourceId, Outcome = auditEvent.Outcome, MetadataJson = auditEvent.MetadataJson });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AuditEvent>> ListAsync(string organizationId, int limit, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.AuditEvents.AsNoTracking().Where(item => item.OrganizationId == organizationId).OrderByDescending(item => item.OccurredAtUtc).Take(limit).Select(item => new AuditEvent(item.EventId, item.OccurredAtUtc, item.OrganizationId, item.ActorUserId, item.Action, item.ResourceType, item.ResourceId, item.Outcome, item.MetadataJson)).ToListAsync(cancellationToken);
    }
}
