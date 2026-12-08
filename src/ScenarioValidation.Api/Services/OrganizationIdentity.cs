using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ScenarioValidation.Api.Services;

public sealed record PlatformUser(string UserId, string ExternalSubjectId, string DisplayName, string Email, string Status);
public sealed record Organization(string OrganizationId, string Name, string Status, string Plan = "Pro", string? ContactEmail = null, string? ContactPhone = null);
public sealed record OrganizationMembership(string MembershipId, string OrganizationId, string UserId, string Status, IReadOnlyList<string> Roles);
public sealed record OrganizationMember(PlatformUser User, OrganizationMembership Membership, LocalCredentialSummary? LocalCredential = null);
public sealed record OrganizationInvitation(string InvitationId, string OrganizationId, string Email, IReadOnlyList<string> ProposedRoles, DateTimeOffset ExpiresAtUtc, string Status);
public sealed record ResolvedPlatformIdentity(PlatformUser User, OrganizationMembership Membership, Organization Organization);
public sealed record CreateInvitationRequest(string Email, IReadOnlyList<string> Roles, DateTimeOffset? ExpiresAtUtc);
public sealed record CreateOrganizationUserRequest(string ExternalSubjectId, string DisplayName, string Email, IReadOnlyList<string> Roles, string? IdentityProvider = null, string? LocalUsername = null, string? LocalPassword = null);
public sealed record UpdateMembershipRequest(IReadOnlyList<string> Roles, string? Status);
public sealed record UpdateOrganizationMemberProfileRequest(string DisplayName, string Email);
public sealed record UpdateOrganizationPlanRequest(string Plan);
public sealed record UpdateOrganizationProfileRequest(string Name, string? ContactEmail, string? ContactPhone);
public static class OrganizationPlans
{
    public static string Normalize(string? plan) => plan?.Trim() switch
    {
        "Basic" => "Basic",
        "Pro" => "Pro",
        "Enterprise" => "Enterprise",
        _ => throw new ArgumentException("Organisation plan must be Basic, Pro, or Enterprise.")
    };
}
public sealed record AcceptInvitationRequest(string Token);
public sealed record LocalSignInRequest(string Username, string Password, string? OrganizationId);
public sealed record UpdateLocalPasswordRequest(string? Username, string Password);
public sealed record LocalCredentialSummary(string Username, DateTimeOffset PasswordChangedAtUtc);

public interface IOrganizationIdentityStore
{
    Task<ResolvedPlatformIdentity?> ResolveAsync(string externalSubjectId, string? requestedOrganizationId, CancellationToken cancellationToken = default);
    Task<Organization?> GetOrganizationAsync(string organizationId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrganizationMembership>> ListMembershipsAsync(string organizationId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrganizationMember>> ListMembersAsync(string organizationId, CancellationToken cancellationToken = default);
    Task<OrganizationMember> CreateUserAsync(string organizationId, CreateOrganizationUserRequest request, CancellationToken cancellationToken = default);
    Task<OrganizationInvitation> CreateInvitationAsync(string organizationId, CreateInvitationRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrganizationInvitation>> ListInvitationsAsync(string organizationId, CancellationToken cancellationToken = default);
    Task<OrganizationMembership?> UpdateMembershipAsync(string organizationId, string membershipId, UpdateMembershipRequest request, CancellationToken cancellationToken = default);
    Task<OrganizationMember?> UpdateMemberProfileAsync(string organizationId, string membershipId, UpdateOrganizationMemberProfileRequest request, CancellationToken cancellationToken = default);
    Task<Organization?> UpdateOrganizationPlanAsync(string organizationId, UpdateOrganizationPlanRequest request, CancellationToken cancellationToken = default);
    Task<Organization?> UpdateOrganizationProfileAsync(string organizationId, UpdateOrganizationProfileRequest request, CancellationToken cancellationToken = default);
    Task<OrganizationMembership?> AcceptInvitationAsync(string externalSubjectId, string displayName, string email, AcceptInvitationRequest request, CancellationToken cancellationToken = default);
    Task<LocalCredentialSummary?> SetLocalPasswordAsync(string organizationId, string membershipId, UpdateLocalPasswordRequest request, CancellationToken cancellationToken = default);
}

public interface IHybridIdentityStore : IOrganizationIdentityStore
{
    Task<ResolvedPlatformIdentity?> AuthenticateLocalAsync(string username, string password, string? requestedOrganizationId, CancellationToken cancellationToken = default);
}

public static class MembershipRoles
{
    private static readonly HashSet<string> Valid = [TrainingRoles.Admin, TrainingRoles.Expert, TrainingRoles.Trainer, TrainingRoles.Trainee];
    public static IReadOnlyList<string> Normalize(IEnumerable<string>? roles)
    {
        var normalized = (roles ?? []).Where(role => !string.IsNullOrWhiteSpace(role)).Select(role => role.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (normalized.Length == 0 || normalized.Any(role => !Valid.Contains(role))) throw new ArgumentException("At least one valid role is required.");
        return normalized;
    }
}

public sealed class SqlServerOrganizationIdentityStore(IDbContextFactory<TrainingPlatformDbContext> factory) : IHybridIdentityStore
{
    public async Task<Organization?> GetOrganizationAsync(string organizationId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var organization = await db.Organizations.AsNoTracking().SingleOrDefaultAsync(item => item.OrganizationId == organizationId, cancellationToken);
        return organization is null ? null : new Organization(organization.OrganizationId, organization.Name, organization.Status, organization.Plan, organization.ContactEmail, organization.ContactPhone);
    }

    public async Task<ResolvedPlatformIdentity?> ResolveAsync(string externalSubjectId, string? requestedOrganizationId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var user = await db.Users.SingleOrDefaultAsync(item => item.ExternalSubjectId == externalSubjectId && item.Status == "active", cancellationToken)
            ?? await db.UserIdentities.Where(item => item.Provider == "Oidc" && item.Subject == externalSubjectId && item.Status == "active")
                .Select(item => item.User).SingleOrDefaultAsync(cancellationToken);
        if (user is null) return null;
        var query = db.OrganizationMemberships.Include(item => item.Organization).Include(item => item.Roles).Where(item => item.UserId == user.UserId && item.Status == "active" && item.Organization.Status == "active");
        if (!string.IsNullOrWhiteSpace(requestedOrganizationId)) query = query.Where(item => item.OrganizationId == requestedOrganizationId);
        var memberships = await query.ToListAsync(cancellationToken);
        if (memberships.Count != 1) return null;
        var membership = memberships[0];
        return new ResolvedPlatformIdentity(ToUser(user), ToMembership(membership), new Organization(membership.Organization.OrganizationId, membership.Organization.Name, membership.Organization.Status, membership.Organization.Plan));
    }

    public async Task<ResolvedPlatformIdentity?> AuthenticateLocalAsync(string username, string password, string? requestedOrganizationId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password)) return null;
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var credential = await db.LocalCredentials.Include(item => item.Identity).ThenInclude(item => item.User)
            .SingleOrDefaultAsync(item => item.Username == username.Trim() && item.Identity.Status == "active" && item.Identity.User.Status == "active", cancellationToken);
        if (credential is null || new PasswordHasher<PlatformUserEntity>().VerifyHashedPassword(credential.Identity.User, credential.PasswordHash, password) == PasswordVerificationResult.Failed) return null;
        return await ResolveUserAsync(db, credential.Identity.User, requestedOrganizationId, cancellationToken);
    }

    private static async Task<ResolvedPlatformIdentity?> ResolveUserAsync(TrainingPlatformDbContext db, PlatformUserEntity user, string? requestedOrganizationId, CancellationToken cancellationToken)
    {
        var query = db.OrganizationMemberships.Include(item => item.Organization).Include(item => item.Roles).Where(item => item.UserId == user.UserId && item.Status == "active" && item.Organization.Status == "active");
        if (!string.IsNullOrWhiteSpace(requestedOrganizationId)) query = query.Where(item => item.OrganizationId == requestedOrganizationId);
        var memberships = await query.ToListAsync(cancellationToken);
        if (memberships.Count != 1) return null;
        var membership = memberships[0];
        return new ResolvedPlatformIdentity(ToUser(user), ToMembership(membership), new Organization(membership.Organization.OrganizationId, membership.Organization.Name, membership.Organization.Status, membership.Organization.Plan));
    }

    public async Task<IReadOnlyList<OrganizationMembership>> ListMembershipsAsync(string organizationId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return (await db.OrganizationMemberships.Include(item => item.Roles).Where(item => item.OrganizationId == organizationId).OrderBy(item => item.UserId).ToListAsync(cancellationToken)).Select(ToMembership).ToList();
    }

    public async Task<IReadOnlyList<OrganizationMember>> ListMembersAsync(string organizationId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var memberships = await db.OrganizationMemberships.Include(item => item.User).Include(item => item.Roles).Where(item => item.OrganizationId == organizationId).OrderBy(item => item.User.Email).ToListAsync(cancellationToken);
        var userIds = memberships.Select(item => item.UserId).ToArray();
        var credentials = await db.LocalCredentials.Include(item => item.Identity).Where(item => userIds.Contains(item.Identity.UserId)).ToListAsync(cancellationToken);
        var credentialsByUser = credentials.ToDictionary(item => item.Identity.UserId, item => new LocalCredentialSummary(item.Username, item.PasswordChangedAtUtc));
        return memberships.Select(item => new OrganizationMember(ToUser(item.User), ToMembership(item), credentialsByUser.GetValueOrDefault(item.UserId))).ToList();
    }

    public async Task<OrganizationMember> CreateUserAsync(string organizationId, CreateOrganizationUserRequest request, CancellationToken cancellationToken = default)
    {
        var subject = request.ExternalSubjectId?.Trim() ?? ""; var email = request.Email.Trim(); var displayName = request.DisplayName.Trim(); var roles = MembershipRoles.Normalize(request.Roles);
        var localUsername = request.LocalUsername?.Trim(); var localPassword = request.LocalPassword;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("Display name and email are required.");
        if (string.IsNullOrWhiteSpace(subject) && string.IsNullOrWhiteSpace(localUsername)) throw new ArgumentException("Provide an external subject ID or a local username.");
        if (!string.IsNullOrWhiteSpace(localUsername) && (string.IsNullOrWhiteSpace(localPassword) || localPassword.Length < 12)) throw new ArgumentException("Local passwords must be at least 12 characters.");
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var user = await db.Users.SingleOrDefaultAsync(item => item.ExternalSubjectId == subject, cancellationToken);
        if (user is null) { user = new PlatformUserEntity { UserId = Guid.NewGuid().ToString("N"), ExternalSubjectId = string.IsNullOrWhiteSpace(subject) ? $"local:{localUsername}" : subject, DisplayName = displayName, Email = email, Status = "active" }; db.Users.Add(user); }
        if (!string.IsNullOrWhiteSpace(localUsername))
        {
            if (await db.LocalCredentials.AnyAsync(item => item.Username == localUsername, cancellationToken)) throw new ArgumentException("That local username is already in use.");
            var identity = new UserIdentityEntity { IdentityId = Guid.NewGuid().ToString("N"), UserId = user.UserId, Provider = "LocalPassword", Subject = localUsername, Status = "active", User = user };
            db.UserIdentities.Add(identity);
            db.LocalCredentials.Add(new LocalCredentialEntity { IdentityId = identity.IdentityId, Username = localUsername, PasswordHash = new PasswordHasher<PlatformUserEntity>().HashPassword(user, localPassword!), PasswordChangedAtUtc = DateTimeOffset.UtcNow, Identity = identity });
        }
        var existingMembership = await db.OrganizationMemberships.Include(item => item.Roles).SingleOrDefaultAsync(item => item.OrganizationId == organizationId && item.UserId == user.UserId, cancellationToken);
        if (existingMembership is not null)
        {
            if (string.IsNullOrWhiteSpace(localUsername)) throw new ArgumentException("This user is already a member of the organization.");
            await db.SaveChangesAsync(cancellationToken);
            return new OrganizationMember(ToUser(user), ToMembership(existingMembership));
        }
        var membership = new OrganizationMembershipEntity { MembershipId = Guid.NewGuid().ToString("N"), OrganizationId = organizationId, UserId = user.UserId, Status = "active", User = user };
        membership.Roles.AddRange(roles.Select(role => new MembershipRoleEntity { Role = role })); db.OrganizationMemberships.Add(membership); await db.SaveChangesAsync(cancellationToken);
        return new OrganizationMember(ToUser(user), ToMembership(membership));
    }

    public async Task<OrganizationInvitation> CreateInvitationAsync(string organizationId, CreateInvitationRequest request, CancellationToken cancellationToken = default)
    {
        var roles = MembershipRoles.Normalize(request.Roles);
        var email = request.Email.Trim();
        if (string.IsNullOrWhiteSpace(email)) throw new ArgumentException("An invitation email is required.");
        var expires = request.ExpiresAtUtc ?? DateTimeOffset.UtcNow.AddDays(7);
        if (expires <= DateTimeOffset.UtcNow) throw new ArgumentException("Invitation expiry must be in the future.");
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var entity = new OrganizationInvitationEntity { InvitationId = Guid.NewGuid().ToString("N"), OrganizationId = organizationId, Email = email, ExpiresAtUtc = expires, Status = "pending", TokenHash = "delivery_required" };
        entity.Roles.AddRange(roles.Select(role => new InvitationRoleEntity { Role = role }));
        db.OrganizationInvitations.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return ToInvitation(entity);
    }

    public async Task<IReadOnlyList<OrganizationInvitation>> ListInvitationsAsync(string organizationId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return (await db.OrganizationInvitations.Include(item => item.Roles).Where(item => item.OrganizationId == organizationId).OrderByDescending(item => item.ExpiresAtUtc).ToListAsync(cancellationToken)).Select(ToInvitation).ToList();
    }

    public async Task<OrganizationMembership?> UpdateMembershipAsync(string organizationId, string membershipId, UpdateMembershipRequest request, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var entity = await db.OrganizationMemberships.Include(item => item.Roles).SingleOrDefaultAsync(item => item.OrganizationId == organizationId && item.MembershipId == membershipId, cancellationToken);
        if (entity is null) return null;
        if (request.Roles is not null) { var roles = MembershipRoles.Normalize(request.Roles); entity.Roles.Clear(); entity.Roles.AddRange(roles.Select(role => new MembershipRoleEntity { Role = role })); }
        if (request.Status is not null && request.Status is not ("active" or "suspended")) throw new ArgumentException("Membership status must be active or suspended.");
        if (request.Status is not null) entity.Status = request.Status;
        await db.SaveChangesAsync(cancellationToken);
        return ToMembership(entity);
    }

    public async Task<OrganizationMember?> UpdateMemberProfileAsync(string organizationId, string membershipId, UpdateOrganizationMemberProfileRequest request, CancellationToken cancellationToken = default)
    {
        var displayName = request.DisplayName?.Trim();
        var email = request.Email?.Trim();
        if (string.IsNullOrWhiteSpace(displayName) || string.IsNullOrWhiteSpace(email)) throw new ArgumentException("Display name and email are required.");

        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var membership = await db.OrganizationMemberships.Include(item => item.User).Include(item => item.Roles)
            .SingleOrDefaultAsync(item => item.OrganizationId == organizationId && item.MembershipId == membershipId, cancellationToken);
        if (membership is null) return null;

        membership.User.DisplayName = displayName;
        membership.User.Email = email;
        await db.SaveChangesAsync(cancellationToken);
        return new OrganizationMember(ToUser(membership.User), ToMembership(membership));
    }

    public async Task<Organization?> UpdateOrganizationPlanAsync(string organizationId, UpdateOrganizationPlanRequest request, CancellationToken cancellationToken = default)
    {
        var plan = OrganizationPlans.Normalize(request.Plan);
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var organization = await db.Organizations.SingleOrDefaultAsync(item => item.OrganizationId == organizationId, cancellationToken);
        if (organization is null) return null;
        organization.Plan = plan;
        await db.SaveChangesAsync(cancellationToken);
        return new Organization(organization.OrganizationId, organization.Name, organization.Status, organization.Plan);
    }

    public async Task<Organization?> UpdateOrganizationProfileAsync(string organizationId, UpdateOrganizationProfileRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) throw new ArgumentException("Organisation name is required.");
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var organization = await db.Organizations.SingleOrDefaultAsync(item => item.OrganizationId == organizationId, cancellationToken);
        if (organization is null) return null;
        organization.Name = request.Name.Trim(); organization.ContactEmail = request.ContactEmail?.Trim(); organization.ContactPhone = request.ContactPhone?.Trim();
        await db.SaveChangesAsync(cancellationToken);
        return new Organization(organization.OrganizationId, organization.Name, organization.Status, organization.Plan, organization.ContactEmail, organization.ContactPhone);
    }

    public async Task<LocalCredentialSummary?> SetLocalPasswordAsync(string organizationId, string membershipId, UpdateLocalPasswordRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 12) throw new ArgumentException("Local passwords must be at least 12 characters.");
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var membership = await db.OrganizationMemberships.Include(item => item.User).SingleOrDefaultAsync(item => item.OrganizationId == organizationId && item.MembershipId == membershipId, cancellationToken);
        if (membership is null) return null;
        var credential = await db.LocalCredentials.Include(item => item.Identity).SingleOrDefaultAsync(item => item.Identity.UserId == membership.UserId, cancellationToken);
        var username = request.Username?.Trim();
        if (credential is null)
        {
            if (string.IsNullOrWhiteSpace(username)) throw new ArgumentException("A local username is required when enabling local password sign-in.");
            if (await db.LocalCredentials.AnyAsync(item => item.Username == username, cancellationToken)) throw new ArgumentException("That local username is already in use.");
            var identity = new UserIdentityEntity { IdentityId = Guid.NewGuid().ToString("N"), UserId = membership.UserId, Provider = "LocalPassword", Subject = username, Status = "active", User = membership.User };
            credential = new LocalCredentialEntity { IdentityId = identity.IdentityId, Username = username, PasswordHash = "", PasswordChangedAtUtc = DateTimeOffset.UtcNow, Identity = identity };
            db.UserIdentities.Add(identity); db.LocalCredentials.Add(credential);
        }
        else if (!string.IsNullOrWhiteSpace(username) && !string.Equals(username, credential.Username, StringComparison.OrdinalIgnoreCase))
        {
            if (await db.LocalCredentials.AnyAsync(item => item.Username == username && item.IdentityId != credential.IdentityId, cancellationToken)) throw new ArgumentException("That local username is already in use.");
            credential.Username = username; credential.Identity.Subject = username;
        }
        credential.PasswordHash = new PasswordHasher<PlatformUserEntity>().HashPassword(membership.User, request.Password);
        credential.PasswordChangedAtUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return new LocalCredentialSummary(credential.Username, credential.PasswordChangedAtUtc);
    }

    public Task<OrganizationMembership?> AcceptInvitationAsync(string externalSubjectId, string displayName, string email, AcceptInvitationRequest request, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Invitation acceptance requires a delivery token provider, which has not been configured.");

    private static PlatformUser ToUser(PlatformUserEntity item) => new(item.UserId, item.ExternalSubjectId, item.DisplayName, item.Email, item.Status);
    private static OrganizationMembership ToMembership(OrganizationMembershipEntity item) => new(item.MembershipId, item.OrganizationId, item.UserId, item.Status, item.Roles.Select(role => role.Role).ToArray());
    private static OrganizationInvitation ToInvitation(OrganizationInvitationEntity item) => new(item.InvitationId, item.OrganizationId, item.Email, item.Roles.Select(role => role.Role).ToArray(), item.ExpiresAtUtc, item.Status);
}

/// <summary>Local development identity data. Production uses the SQL Server implementation.</summary>
public sealed class FileOrganizationIdentityStore(IWebHostEnvironment environment) : IHybridIdentityStore
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _path = Path.Combine(environment.ContentRootPath, "identity-data", "identity.json");

    public async Task<Organization?> GetOrganizationAsync(string organizationId, CancellationToken cancellationToken = default) =>
        (await ReadAsync(cancellationToken)).Organizations.SingleOrDefault(item => item.OrganizationId == organizationId);

    public async Task<ResolvedPlatformIdentity?> ResolveAsync(string externalSubjectId, string? requestedOrganizationId, CancellationToken cancellationToken = default)
    {
        var data = await ReadAsync(cancellationToken);
        var user = data.Users.SingleOrDefault(item => item.ExternalSubjectId == externalSubjectId && item.Status == "active");
        if (user is null) return null;
        var memberships = data.Memberships.Where(item => item.UserId == user.UserId && item.Status == "active" && (requestedOrganizationId is null || item.OrganizationId == requestedOrganizationId)).ToArray();
        if (memberships.Length != 1) return null;
        var organization = data.Organizations.SingleOrDefault(item => item.OrganizationId == memberships[0].OrganizationId && item.Status == "active");
        return organization is null ? null : new ResolvedPlatformIdentity(user, memberships[0], organization);
    }

    public async Task<ResolvedPlatformIdentity?> AuthenticateLocalAsync(string username, string password, string? requestedOrganizationId, CancellationToken cancellationToken = default)
    {
        var data = await ReadAsync(cancellationToken);
        var credential = (data.LocalCredentials ?? []).FirstOrDefault(item => string.Equals(item.Username, username.Trim(), StringComparison.OrdinalIgnoreCase));
        if (credential is null) return null;
        var user = data.Users.SingleOrDefault(item => item.UserId == credential.UserId && item.Status == "active");
        if (user is null || new PasswordHasher<PlatformUser>().VerifyHashedPassword(user, credential.PasswordHash, password) == PasswordVerificationResult.Failed) return null;
        var memberships = data.Memberships.Where(item => item.UserId == user.UserId && item.Status == "active" && (requestedOrganizationId is null || item.OrganizationId == requestedOrganizationId)).ToArray();
        if (memberships.Length != 1) return null;
        var organization = data.Organizations.SingleOrDefault(item => item.OrganizationId == memberships[0].OrganizationId && item.Status == "active");
        return organization is null ? null : new ResolvedPlatformIdentity(user, memberships[0], organization);
    }

    public async Task<IReadOnlyList<OrganizationMembership>> ListMembershipsAsync(string organizationId, CancellationToken cancellationToken = default) => (await ReadAsync(cancellationToken)).Memberships.Where(item => item.OrganizationId == organizationId).ToArray();

    public async Task<IReadOnlyList<OrganizationMember>> ListMembersAsync(string organizationId, CancellationToken cancellationToken = default)
    {
        var data = await ReadAsync(cancellationToken);
        var credentials = (data.LocalCredentials ?? []).ToDictionary(item => item.UserId, item => new LocalCredentialSummary(item.Username, DateTimeOffset.MinValue));
        return data.Memberships.Where(item => item.OrganizationId == organizationId).Join(data.Users, membership => membership.UserId, user => user.UserId, (membership, user) => new OrganizationMember(user, membership, credentials.GetValueOrDefault(user.UserId))).OrderBy(item => item.User.Email).ToArray();
    }

    public async Task<OrganizationMember> CreateUserAsync(string organizationId, CreateOrganizationUserRequest request, CancellationToken cancellationToken = default)
    {
        var subject = request.ExternalSubjectId?.Trim() ?? ""; var email = request.Email.Trim(); var displayName = request.DisplayName.Trim(); var roles = MembershipRoles.Normalize(request.Roles); var localUsername = request.LocalUsername?.Trim(); var localPassword = request.LocalPassword;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("Display name and email are required.");
        if (string.IsNullOrWhiteSpace(subject) && string.IsNullOrWhiteSpace(localUsername)) throw new ArgumentException("Provide an external subject ID or a local username.");
        if (!string.IsNullOrWhiteSpace(localUsername) && (string.IsNullOrWhiteSpace(localPassword) || localPassword.Length < 12)) throw new ArgumentException("Local passwords must be at least 12 characters.");
        OrganizationMember? created = null;
        await EditAsync(data =>
        {
            if (!string.IsNullOrWhiteSpace(localUsername) && (data.LocalCredentials ?? []).Any(item => string.Equals(item.Username, localUsername, StringComparison.OrdinalIgnoreCase))) throw new ArgumentException("That local username is already in use.");
            var user = data.Users.SingleOrDefault(item => item.ExternalSubjectId == subject) ?? new PlatformUser(Guid.NewGuid().ToString("N"), string.IsNullOrWhiteSpace(subject) ? $"local:{localUsername}" : subject, displayName, email, "active");
            if (data.Memberships.Any(item => item.OrganizationId == organizationId && item.UserId == user.UserId)) throw new ArgumentException("This user is already a member of the organization.");
            var membership = new OrganizationMembership(Guid.NewGuid().ToString("N"), organizationId, user.UserId, "active", roles); created = new OrganizationMember(user, membership);
            var credentials = string.IsNullOrWhiteSpace(localUsername) ? data.LocalCredentials ?? [] : [.. (data.LocalCredentials ?? []), new LocalCredential(user.UserId, localUsername, new PasswordHasher<PlatformUser>().HashPassword(user, localPassword!))];
            return data with { Users = data.Users.Any(item => item.UserId == user.UserId) ? data.Users : [.. data.Users, user], Memberships = [.. data.Memberships, membership], LocalCredentials = credentials };
        }, cancellationToken);
        return created!;
    }

    public async Task<OrganizationInvitation> CreateInvitationAsync(string organizationId, CreateInvitationRequest request, CancellationToken cancellationToken = default)
    {
        var roles = MembershipRoles.Normalize(request.Roles); var email = request.Email.Trim();
        if (string.IsNullOrWhiteSpace(email)) throw new ArgumentException("An invitation email is required.");
        var invitation = new OrganizationInvitation(Guid.NewGuid().ToString("N"), organizationId, email, roles, request.ExpiresAtUtc ?? DateTimeOffset.UtcNow.AddDays(7), "pending");
        await EditAsync(data => data with { Invitations = [.. data.Invitations, invitation] }, cancellationToken);
        return invitation;
    }

    public async Task<IReadOnlyList<OrganizationInvitation>> ListInvitationsAsync(string organizationId, CancellationToken cancellationToken = default) => (await ReadAsync(cancellationToken)).Invitations.Where(item => item.OrganizationId == organizationId).OrderByDescending(item => item.ExpiresAtUtc).ToArray();

    public async Task<OrganizationMembership?> UpdateMembershipAsync(string organizationId, string membershipId, UpdateMembershipRequest request, CancellationToken cancellationToken = default)
    {
        OrganizationMembership? updated = null;
        await EditAsync(data =>
        {
            var index = Array.FindIndex(data.Memberships, item => item.OrganizationId == organizationId && item.MembershipId == membershipId);
            if (index < 0) return data;
            var current = data.Memberships[index]; var status = request.Status ?? current.Status;
            if (status is not ("active" or "suspended")) throw new ArgumentException("Membership status must be active or suspended.");
            updated = current with { Roles = request.Roles is null ? current.Roles : MembershipRoles.Normalize(request.Roles), Status = status };
            var memberships = data.Memberships.ToArray(); memberships[index] = updated; return data with { Memberships = memberships };
        }, cancellationToken);
        return updated;
    }

    public async Task<Organization?> UpdateOrganizationProfileAsync(string organizationId, UpdateOrganizationProfileRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) throw new ArgumentException("Organisation name is required.");
        Organization? updated = null;
        await EditAsync(data =>
        {
            var index = Array.FindIndex(data.Organizations, item => item.OrganizationId == organizationId);
            if (index < 0) return data;
            updated = data.Organizations[index] with { Name = request.Name.Trim(), ContactEmail = request.ContactEmail?.Trim(), ContactPhone = request.ContactPhone?.Trim() };
            var organizations = data.Organizations.ToArray(); organizations[index] = updated;
            return data with { Organizations = organizations };
        }, cancellationToken);
        return updated;
    }

    public async Task<OrganizationMember?> UpdateMemberProfileAsync(string organizationId, string membershipId, UpdateOrganizationMemberProfileRequest request, CancellationToken cancellationToken = default)
    {
        var displayName = request.DisplayName?.Trim();
        var email = request.Email?.Trim();
        if (string.IsNullOrWhiteSpace(displayName) || string.IsNullOrWhiteSpace(email)) throw new ArgumentException("Display name and email are required.");

        OrganizationMember? updated = null;
        await EditAsync(data =>
        {
            var membership = data.Memberships.SingleOrDefault(item => item.OrganizationId == organizationId && item.MembershipId == membershipId);
            if (membership is null) return data;
            var index = Array.FindIndex(data.Users, item => item.UserId == membership.UserId);
            if (index < 0) return data;

            var user = data.Users[index] with { DisplayName = displayName, Email = email };
            var users = data.Users.ToArray();
            users[index] = user;
            updated = new OrganizationMember(user, membership);
            return data with { Users = users };
        }, cancellationToken);
        return updated;
    }

    public async Task<Organization?> UpdateOrganizationPlanAsync(string organizationId, UpdateOrganizationPlanRequest request, CancellationToken cancellationToken = default)
    {
        var plan = OrganizationPlans.Normalize(request.Plan);
        Organization? updated = null;
        await EditAsync(data =>
        {
            var index = Array.FindIndex(data.Organizations, item => item.OrganizationId == organizationId);
            if (index < 0) return data;
            updated = data.Organizations[index] with { Plan = plan };
            var organizations = data.Organizations.ToArray(); organizations[index] = updated;
            return data with { Organizations = organizations };
        }, cancellationToken);
        return updated;
    }

    public async Task<LocalCredentialSummary?> SetLocalPasswordAsync(string organizationId, string membershipId, UpdateLocalPasswordRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 12) throw new ArgumentException("Local passwords must be at least 12 characters.");
        LocalCredentialSummary? result = null;
        await EditAsync(data =>
        {
            var membership = data.Memberships.SingleOrDefault(item => item.OrganizationId == organizationId && item.MembershipId == membershipId);
            if (membership is null) return data;
            var credentials = (data.LocalCredentials ?? []).ToList(); var index = credentials.FindIndex(item => item.UserId == membership.UserId);
            var username = request.Username?.Trim();
            if (index < 0)
            {
                if (string.IsNullOrWhiteSpace(username)) throw new ArgumentException("A local username is required when enabling local password sign-in.");
                if (credentials.Any(item => string.Equals(item.Username, username, StringComparison.OrdinalIgnoreCase))) throw new ArgumentException("That local username is already in use.");
                var user = data.Users.Single(item => item.UserId == membership.UserId); credentials.Add(new LocalCredential(membership.UserId, username, new PasswordHasher<PlatformUser>().HashPassword(user, request.Password))); result = new LocalCredentialSummary(username, DateTimeOffset.UtcNow);
            }
            else
            {
                var current = credentials[index]; var finalUsername = string.IsNullOrWhiteSpace(username) ? current.Username : username;
                if (!string.Equals(finalUsername, current.Username, StringComparison.OrdinalIgnoreCase) && credentials.Any(item => string.Equals(item.Username, finalUsername, StringComparison.OrdinalIgnoreCase))) throw new ArgumentException("That local username is already in use.");
                var user = data.Users.Single(item => item.UserId == membership.UserId); credentials[index] = new LocalCredential(current.UserId, finalUsername, new PasswordHasher<PlatformUser>().HashPassword(user, request.Password)); result = new LocalCredentialSummary(finalUsername, DateTimeOffset.UtcNow);
            }
            return data with { LocalCredentials = credentials.ToArray() };
        }, cancellationToken);
        return result;
    }

    public Task<OrganizationMembership?> AcceptInvitationAsync(string externalSubjectId, string displayName, string email, AcceptInvitationRequest request, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Invitation acceptance requires a delivery token provider, which has not been configured.");

    private async Task<IdentityData> ReadAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken); try { return await ReadUnsafeAsync(cancellationToken); } finally { _gate.Release(); }
    }
    private async Task EditAsync(Func<IdentityData, IdentityData> edit, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken); try { var data = edit(await ReadUnsafeAsync(cancellationToken)); Directory.CreateDirectory(Path.GetDirectoryName(_path)!); await File.WriteAllTextAsync(_path, JsonSerializer.Serialize(data, new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true }), cancellationToken); } finally { _gate.Release(); }
    }
    private async Task<IdentityData> ReadUnsafeAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_path)) return IdentityData.Seed;
        return JsonSerializer.Deserialize<IdentityData>(await File.ReadAllTextAsync(_path, cancellationToken), new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? IdentityData.Seed;
    }
    private sealed record LocalCredential(string UserId, string Username, string PasswordHash);
    private sealed record IdentityData(PlatformUser[] Users, Organization[] Organizations, OrganizationMembership[] Memberships, OrganizationInvitation[] Invitations, LocalCredential[]? LocalCredentials = null)
    {
        public static readonly IdentityData Seed = CreateSeed();

        private static IdentityData CreateSeed()
        {
            var users = new[]
            {
                new PlatformUser("admin-demo", "admin-demo", "Demo Admin", "admin@example.test", "active"),
                new PlatformUser("expert-demo", "expert-demo", "Demo Expert", "expert@example.test", "active"),
                new PlatformUser("trainer-demo", "trainer-demo", "Demo Trainer", "trainer@example.test", "active"),
                new PlatformUser("trainee-demo", "trainee-demo", "Demo Trainee", "trainee@example.test", "active"),
                new PlatformUser("trainer-other-org", "trainer-other-org", "Other Organisation Trainer", "other@example.test", "active")
            };
            var passwordHasher = new PasswordHasher<PlatformUser>();
            var credentials = users.Select(user => new LocalCredential(user.UserId, user.ExternalSubjectId, passwordHasher.HashPassword(user, "TrainingDemo123!"))).ToArray();

            return new IdentityData(
                users,
                [new("ORG_DEMO", "Demo Organisation", "active"), new("ORG_OTHER", "Other Organisation", "active")],
                [new("membership-admin", "ORG_DEMO", "admin-demo", "active", [TrainingRoles.Admin]), new("membership-expert", "ORG_DEMO", "expert-demo", "active", [TrainingRoles.Expert]), new("membership-trainer", "ORG_DEMO", "trainer-demo", "active", [TrainingRoles.Trainer]), new("membership-trainee", "ORG_DEMO", "trainee-demo", "active", [TrainingRoles.Trainee]), new("membership-other", "ORG_OTHER", "trainer-other-org", "active", [TrainingRoles.Trainer])],
                [],
                credentials);
        }
    }
}
