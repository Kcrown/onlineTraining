using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace ScenarioValidation.Api.Services;

public static class TrainingRoles
{
    public const string Admin = "Admin";
    public const string Expert = "Expert";
    public const string Trainer = "Trainer";
    public const string Trainee = "Trainee";
}

public sealed record DevelopmentUser(string UserId, string DisplayName, string OrganizationId, string Role);

public interface IIdentityDirectory
{
    DevelopmentUser? Find(string userId);
}

public sealed class DevelopmentIdentityDirectory : IIdentityDirectory
{
    private static readonly IReadOnlyDictionary<string, DevelopmentUser> Users = new Dictionary<string, DevelopmentUser>(StringComparer.OrdinalIgnoreCase)
    {
        ["admin-demo"] = new("admin-demo", "Demo Admin", "ORG_DEMO", TrainingRoles.Admin),
        ["expert-demo"] = new("expert-demo", "Demo Expert", "ORG_DEMO", TrainingRoles.Expert),
        ["trainer-demo"] = new("trainer-demo", "Demo Trainer", "ORG_DEMO", TrainingRoles.Trainer),
        ["trainee-demo"] = new("trainee-demo", "Demo Trainee", "ORG_DEMO", TrainingRoles.Trainee),
        ["trainer-other-org"] = new("trainer-other-org", "Other Organisation Trainer", "ORG_OTHER", TrainingRoles.Trainer)
    };

    public DevelopmentUser? Find(string userId) => Users.GetValueOrDefault(userId);
}

/// <summary>Local-only identity scheme. Replace with OpenID Connect or an external identity provider before production.</summary>
public sealed class DevelopmentHeaderAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string AuthenticationSchemeName = "DevelopmentHeader";
    public const string UserHeader = "X-Training-User";
    private readonly IOrganizationIdentityStore _identities;

    public DevelopmentHeaderAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, IOrganizationIdentityStore identities)
        : base(options, logger, encoder) => _identities = identities;

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var userId = Request.Headers[UserHeader].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(userId)) return AuthenticateResult.NoResult();
        var organizationId = Request.Headers["X-Training-Organization"].FirstOrDefault();
        var resolved = await _identities.ResolveAsync(userId, organizationId, Context.RequestAborted);
        if (resolved is null) return AuthenticateResult.Fail("Unknown development user or no single active organisation membership.");
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, resolved.User.UserId), new(ClaimTypes.Name, resolved.User.DisplayName), new("organization_id", resolved.Organization.OrganizationId), new("membership_id", resolved.Membership.MembershipId) };
        claims.AddRange(resolved.Membership.Roles.Select(role => new Claim(ClaimTypes.Role, role)));
        var identity = new ClaimsIdentity(claims, AuthenticationSchemeName);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), AuthenticationSchemeName));
    }
}

public static class UserClaims
{
    public static string UserId(this ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new InvalidOperationException("Authenticated user ID is missing.");
    public static string OrganizationId(this ClaimsPrincipal user) => user.FindFirstValue("organization_id") ?? throw new InvalidOperationException("Authenticated organization ID is missing.");
}

public static class PlatformClaims
{
    public static ClaimsPrincipal Create(ResolvedPlatformIdentity resolved, string authenticationType)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, resolved.User.UserId), new(ClaimTypes.Name, resolved.User.DisplayName),
            new("organization_id", resolved.Organization.OrganizationId), new("membership_id", resolved.Membership.MembershipId),
            new("identity_provider", authenticationType)
        };
        claims.AddRange(resolved.Membership.Roles.Select(role => new Claim(ClaimTypes.Role, role)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType));
    }
}

public sealed class OidcAuthenticationOptions
{
    public string Mode { get; set; } = "DevelopmentHeader";
    public string? Authority { get; set; }
    public string? Audience { get; set; }
    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }
    public string ActiveOrganizationHeader { get; set; } = "X-Training-Organization";
}

public static class OidcIdentityEnrichment
{
    public static async Task EnrichAsync(TokenValidatedContext context, OidcAuthenticationOptions options)
    {
        var principal = await CreatePrincipalAsync(context.HttpContext, context.Principal, options);
        if (principal is null) { context.Fail("No single active organisation membership was found. Select an authorised organisation or contact an administrator."); return; }
        context.Principal = principal;
    }

    public static async Task<ClaimsPrincipal?> CreatePrincipalAsync(HttpContext httpContext, ClaimsPrincipal? incomingPrincipal, OidcAuthenticationOptions options)
    {
        var subject = incomingPrincipal?.FindFirstValue("sub") ?? incomingPrincipal?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(subject)) return null;
        var requestedOrganizationId = httpContext.Request.Headers[options.ActiveOrganizationHeader].FirstOrDefault();
        var store = httpContext.RequestServices.GetRequiredService<IOrganizationIdentityStore>();
        var resolved = await store.ResolveAsync(subject, requestedOrganizationId, httpContext.RequestAborted);
        if (resolved is null) return null;
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, resolved.User.UserId), new(ClaimTypes.Name, resolved.User.DisplayName),
            new("organization_id", resolved.Organization.OrganizationId), new("membership_id", resolved.Membership.MembershipId),
            new("external_subject_id", resolved.User.ExternalSubjectId)
        };
        claims.AddRange(resolved.Membership.Roles.Select(role => new Claim(ClaimTypes.Role, role)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, JwtBearerDefaults.AuthenticationScheme));
    }
}
