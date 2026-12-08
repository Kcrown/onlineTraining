using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using ScenarioValidation.Api.Services;

LocalEnvironment.Load();
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<ScenarioValidator>();
var storageProvider = builder.Configuration["Storage:Provider"] ?? "File";
var useSqlServer = string.Equals(storageProvider, "SqlServer", StringComparison.OrdinalIgnoreCase);
if (useSqlServer)
{
    var connectionString = builder.Configuration.GetConnectionString("TrainingPlatform");
    if (string.IsNullOrWhiteSpace(connectionString))
        throw new InvalidOperationException("ConnectionStrings:TrainingPlatform is required when Storage:Provider is SqlServer.");
    builder.Services.AddDbContextFactory<TrainingPlatformDbContext>(options => options.UseSqlServer(connectionString));
    builder.Services.AddHostedService<SqlServerDatabaseMigrationService>();
    builder.Services.AddSingleton<ITrainingSessionStore, SqlServerTrainingSessionStore>();
    builder.Services.AddSingleton<IScenarioDraftStore, SqlServerScenarioDraftStore>();
    builder.Services.AddSingleton<IPublishedScenarioStore, SqlServerPublishedScenarioStore>();
    builder.Services.AddSingleton<IAuditEventStore, SqlServerAuditEventStore>();
    builder.Services.AddSingleton<SqlServerOrganizationIdentityStore>();
    builder.Services.AddSingleton<IOrganizationIdentityStore>(services => services.GetRequiredService<SqlServerOrganizationIdentityStore>());
    builder.Services.AddSingleton<IHybridIdentityStore>(services => services.GetRequiredService<SqlServerOrganizationIdentityStore>());
}
else if (string.Equals(storageProvider, "File", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<ITrainingSessionStore, FileTrainingSessionStore>();
    builder.Services.AddSingleton<IScenarioDraftStore, FileScenarioDraftStore>();
    builder.Services.AddSingleton<IPublishedScenarioStore, FilePublishedScenarioStore>();
    builder.Services.AddSingleton<IAuditEventStore, FileAuditEventStore>();
    builder.Services.AddSingleton<FileOrganizationIdentityStore>();
    builder.Services.AddSingleton<IOrganizationIdentityStore>(services => services.GetRequiredService<FileOrganizationIdentityStore>());
    builder.Services.AddSingleton<IHybridIdentityStore>(services => services.GetRequiredService<FileOrganizationIdentityStore>());
}
else
{
    throw new InvalidOperationException("Storage:Provider must be File or SqlServer.");
}
builder.Services.Configure<OidcAuthenticationOptions>(builder.Configuration.GetSection("Authentication"));
var authenticationOptions = builder.Configuration.GetSection("Authentication").Get<OidcAuthenticationOptions>() ?? new OidcAuthenticationOptions();
if (string.Equals(authenticationOptions.Mode, "DevelopmentHeader", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddAuthentication(DevelopmentHeaderAuthenticationHandler.AuthenticationSchemeName)
        .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, DevelopmentHeaderAuthenticationHandler>(DevelopmentHeaderAuthenticationHandler.AuthenticationSchemeName, _ => { });
}
else if (string.Equals(authenticationOptions.Mode, "Oidc", StringComparison.OrdinalIgnoreCase) || string.Equals(authenticationOptions.Mode, "Hybrid", StringComparison.OrdinalIgnoreCase))
{
    if (string.Equals(authenticationOptions.Mode, "Oidc", StringComparison.OrdinalIgnoreCase) && (string.IsNullOrWhiteSpace(authenticationOptions.Authority) || string.IsNullOrWhiteSpace(authenticationOptions.ClientId)))
        throw new InvalidOperationException("Authentication:Authority and Authentication:ClientId are required when Authentication:Mode is Oidc.");
    builder.Services.AddAuthentication(options =>
        {
            options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        })
        .AddCookie(options =>
        {
            options.Cookie.Name = "training-platform.session";
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.LoginPath = "/login.html";
            options.Events.OnRedirectToLogin = context =>
            {
                if (context.Request.Path.StartsWithSegments("/api")) { context.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; }
                context.Response.Redirect(context.RedirectUri);
                return Task.CompletedTask;
            };
        })
        ;
    if (!string.IsNullOrWhiteSpace(authenticationOptions.Authority) && !string.IsNullOrWhiteSpace(authenticationOptions.ClientId)) builder.Services.AddAuthentication().AddOpenIdConnect(options => {
            options.Authority = authenticationOptions.Authority;
            options.ClientId = authenticationOptions.ClientId;
            options.ClientSecret = authenticationOptions.ClientSecret;
            options.ResponseType = "code";
            options.UsePkce = true;
            options.SaveTokens = false;
            options.Events = new OpenIdConnectEvents
            {
                OnTokenValidated = async context =>
                {
                    var principal = await OidcIdentityEnrichment.CreatePrincipalAsync(context.HttpContext, context.Principal, authenticationOptions);
                    if (principal is null) context.Fail("No single active organisation membership was found."); else context.Principal = principal;
                }
            };
        });
}
else throw new InvalidOperationException("Authentication:Mode must be DevelopmentHeader, Oidc or Hybrid.");
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    options.AddPolicy("ExpertAccess", policy => policy.RequireRole(TrainingRoles.Expert, TrainingRoles.Admin));
    options.AddPolicy("TrainerAccess", policy => policy.RequireRole(TrainingRoles.Trainer, TrainingRoles.Admin));
    options.AddPolicy("TraineeAccess", policy => policy.RequireRole(TrainingRoles.Trainee, TrainingRoles.Admin));
    options.AddPolicy("AdminAccess", policy => policy.RequireRole(TrainingRoles.Admin));
});
builder.Services.AddSingleton<ScenarioPublisher>();
builder.Services.Configure<OpenAiAssessmentOptions>(builder.Configuration.GetSection("OpenAI"));
builder.Services.AddSingleton<IOrganizationAiCapabilityService, OrganizationAiCapabilityService>();
builder.Services.AddSingleton<ApplicationVersionService>();
builder.Services.AddHttpClient<OpenAiResponseAssessor>(client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddHttpClient<OpenAiCustomerDialogueGenerator>(client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddHttpClient<OpenAiCompletedSessionReportGenerator>(client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddTransient<ResilientCustomerDialogueGenerator>();
builder.Services.AddSingleton<DeterministicResponseAssessor>();
builder.Services.AddSingleton<DeterministicCustomerDialogueGenerator>();
builder.Services.AddSingleton<DeterministicCompletedSessionReportGenerator>();
builder.Services.AddSingleton<IResponseAssessor>(services =>
{
    var options = services.GetRequiredService<IOptions<OpenAiAssessmentOptions>>().Value;
    return options.Enabled
        ? services.GetRequiredService<OpenAiResponseAssessor>()
        : services.GetRequiredService<DeterministicResponseAssessor>();
});
builder.Services.AddSingleton<ICustomerDialogueGenerator>(services =>
{
    var options = services.GetRequiredService<IOptions<OpenAiAssessmentOptions>>().Value;
    return options.Enabled
        ? services.GetRequiredService<ResilientCustomerDialogueGenerator>()
        : services.GetRequiredService<DeterministicCustomerDialogueGenerator>();
});
builder.Services.AddSingleton<ICompletedSessionReportGenerator>(services =>
{
    var options = services.GetRequiredService<IOptions<OpenAiAssessmentOptions>>().Value;
    return options.Enabled
        ? services.GetRequiredService<OpenAiCompletedSessionReportGenerator>()
        : services.GetRequiredService<DeterministicCompletedSessionReportGenerator>();
});
builder.Services.AddSingleton<ScenarioDesignerService>();
builder.Services.AddSingleton<TrainingReportingService>();
builder.Services.AddSingleton<TrainingRuntime>();
builder.Services.AddSingleton<AuditService>();
builder.Services.AddSingleton<EvaluationCalibrationService>(services =>
{
    var environment = services.GetRequiredService<IWebHostEnvironment>();
    var root = new DirectoryInfo(environment.ContentRootPath);
    while (root is not null && !File.Exists(Path.Combine(root.FullName, "README.md"))) root = root.Parent;
    if (root is null) throw new DirectoryNotFoundException("Repository root was not found.");
    return new EvaluationCalibrationService(services.GetRequiredService<IResponseAssessor>(), Path.Combine(root.FullName, "scenarios", "handling-angry-customer.v0.1.json"), Path.Combine(root.FullName, "calibration", "angry-customer.v0.1.json"));
});

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();
app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    context.Response.Headers.Append("Referrer-Policy", "no-referrer");
    await next();
});
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

app.MapGet("/api/auth/config", () => Results.Ok(new { mode = authenticationOptions.Mode, localPasswordEnabled = string.Equals(authenticationOptions.Mode, "Hybrid", StringComparison.OrdinalIgnoreCase), externalProviderEnabled = !string.IsNullOrWhiteSpace(authenticationOptions.Authority) && !string.IsNullOrWhiteSpace(authenticationOptions.ClientId) })).AllowAnonymous();
app.MapGet("/api/auth/signin", (string? returnUrl) =>
    (!string.IsNullOrWhiteSpace(authenticationOptions.Authority) && !string.IsNullOrWhiteSpace(authenticationOptions.ClientId))
        ? Results.Challenge(new Microsoft.AspNetCore.Authentication.AuthenticationProperties { RedirectUri = string.IsNullOrWhiteSpace(returnUrl) || !returnUrl.StartsWith('/') ? "/" : returnUrl }, new List<string> { OpenIdConnectDefaults.AuthenticationScheme })
        : Results.BadRequest(new { message = "No external identity provider is configured." })).AllowAnonymous();
app.MapPost("/api/auth/local/signin", async (LocalSignInRequest request, HttpContext context, IHybridIdentityStore identities, CancellationToken cancellationToken) =>
{
    if (!string.Equals(authenticationOptions.Mode, "Hybrid", StringComparison.OrdinalIgnoreCase)) return Results.NotFound();
    var resolved = await identities.AuthenticateLocalAsync(request.Username, request.Password, request.OrganizationId, cancellationToken);
    if (resolved is null) return Results.Unauthorized();
    var principal = PlatformClaims.Create(resolved, "LocalPassword");
    await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
    return Results.Ok(new { destinations = PortalDestinations(principal), userId = resolved.User.UserId });
}).AllowAnonymous();
app.MapPost("/api/auth/signout", () =>
    string.Equals(authenticationOptions.Mode, "Oidc", StringComparison.OrdinalIgnoreCase)
        ? Results.SignOut(new Microsoft.AspNetCore.Authentication.AuthenticationProperties(), new List<string> { CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme })
        : string.Equals(authenticationOptions.Mode, "Hybrid", StringComparison.OrdinalIgnoreCase) ? Results.SignOut(new Microsoft.AspNetCore.Authentication.AuthenticationProperties(), new List<string> { CookieAuthenticationDefaults.AuthenticationScheme }) : Results.NoContent()).AllowAnonymous();

app.MapGet("/api/auth/me", (HttpContext context) => Results.Ok(new
{
    userId = context.User.UserId(),
    displayName = context.User.Identity?.Name,
    organizationId = context.User.OrganizationId(),
    roles = context.User.FindAll(System.Security.Claims.ClaimTypes.Role).Select(item => item.Value).ToArray(),
    mode = authenticationOptions.Mode,
    destinations = PortalDestinations(context.User)
}));

app.MapGet("/api/organization/memberships", async (HttpContext context, IOrganizationIdentityStore identities, CancellationToken cancellationToken) =>
    Results.Ok(await identities.ListMembershipsAsync(context.User.OrganizationId(), cancellationToken))).RequireAuthorization("AdminAccess");

app.MapGet("/api/organization/members", async (HttpContext context, IOrganizationIdentityStore identities, CancellationToken cancellationToken) =>
    Results.Ok(await identities.ListMembersAsync(context.User.OrganizationId(), cancellationToken))).RequireAuthorization("AdminAccess");

app.MapGet("/api/organization/ai-capabilities", async (HttpContext context, IOrganizationAiCapabilityService capabilities, CancellationToken cancellationToken) =>
    Results.Ok(await capabilities.GetAsync(context.User.OrganizationId(), cancellationToken)));

app.MapGet("/api/app/context", async (HttpContext context, IOrganizationIdentityStore identities, IOrganizationAiCapabilityService capabilities, ApplicationVersionService version, CancellationToken cancellationToken) =>
{
    var organization = await identities.GetOrganizationAsync(context.User.OrganizationId(), cancellationToken);
    return Results.Ok(new { organization = organization ?? new Organization(context.User.OrganizationId(), context.User.OrganizationId(), "active"), capabilities = await capabilities.GetAsync(context.User.OrganizationId(), cancellationToken), application = version.Get() });
});

app.MapPut("/api/organization/plan", async (UpdateOrganizationPlanRequest request, HttpContext context, IOrganizationIdentityStore identities, IOrganizationAiCapabilityService capabilities, AuditService audit, CancellationToken cancellationToken) =>
{
    try
    {
        var organization = await identities.UpdateOrganizationPlanAsync(context.User.OrganizationId(), request, cancellationToken);
        if (organization is null) return Results.NotFound();
        await audit.RecordAsync(context.User, "organization.plan_updated", "organization", organization.OrganizationId, "success", new { organization.Plan }, cancellationToken);
        return Results.Ok(await capabilities.GetAsync(organization.OrganizationId, cancellationToken));
    }
    catch (ArgumentException exception) { return Results.BadRequest(new { message = exception.Message }); }
}).RequireAuthorization("AdminAccess");

app.MapPut("/api/organization/profile", async (UpdateOrganizationProfileRequest request, HttpContext context, IOrganizationIdentityStore identities, AuditService audit, CancellationToken cancellationToken) =>
{
    try
    {
        var organization = await identities.UpdateOrganizationProfileAsync(context.User.OrganizationId(), request, cancellationToken);
        if (organization is null) return Results.NotFound();
        await audit.RecordAsync(context.User, "organization.profile_updated", "organization", organization.OrganizationId, "success", new { organization.Name, organization.ContactEmail, organization.ContactPhone }, cancellationToken);
        return Results.Ok(organization);
    }
    catch (ArgumentException exception) { return Results.BadRequest(new { message = exception.Message }); }
}).RequireAuthorization("AdminAccess");

app.MapPost("/api/organization/members", async (CreateOrganizationUserRequest request, HttpContext context, IOrganizationIdentityStore identities, AuditService audit, CancellationToken cancellationToken) =>
{
    try
    {
        var member = await identities.CreateUserAsync(context.User.OrganizationId(), request, cancellationToken);
        await audit.RecordAsync(context.User, "organization.member_created", "membership", member.Membership.MembershipId, "success", new { member.User.Email, member.Membership.Roles }, cancellationToken);
        return Results.Created($"/api/organization/members/{member.Membership.MembershipId}", member);
    }
    catch (ArgumentException exception) { return Results.BadRequest(new { message = exception.Message }); }
}).RequireAuthorization("AdminAccess");

app.MapGet("/api/organization/invitations", async (HttpContext context, IOrganizationIdentityStore identities, CancellationToken cancellationToken) =>
    Results.Ok(await identities.ListInvitationsAsync(context.User.OrganizationId(), cancellationToken))).RequireAuthorization("AdminAccess");

app.MapPost("/api/organization/invitations", async (CreateInvitationRequest request, HttpContext context, IOrganizationIdentityStore identities, AuditService audit, CancellationToken cancellationToken) =>
{
    try
    {
        var invitation = await identities.CreateInvitationAsync(context.User.OrganizationId(), request, cancellationToken);
        await audit.RecordAsync(context.User, "organization.invitation_created", "invitation", invitation.InvitationId, "success", new { invitation.Email, invitation.ProposedRoles, invitation.ExpiresAtUtc }, cancellationToken);
        return Results.Created($"/api/organization/invitations/{invitation.InvitationId}", invitation);
    }
    catch (ArgumentException exception) { return Results.BadRequest(new { message = exception.Message }); }
}).RequireAuthorization("AdminAccess");

app.MapPut("/api/organization/memberships/{membershipId}", async (string membershipId, UpdateMembershipRequest request, HttpContext context, IOrganizationIdentityStore identities, AuditService audit, CancellationToken cancellationToken) =>
{
    try
    {
        var membership = await identities.UpdateMembershipAsync(context.User.OrganizationId(), membershipId, request, cancellationToken);
        if (membership is null) return Results.NotFound();
        await audit.RecordAsync(context.User, "organization.membership_updated", "membership", membershipId, "success", new { membership.Roles, membership.Status }, cancellationToken);
        return Results.Ok(membership);
    }
    catch (ArgumentException exception) { return Results.BadRequest(new { message = exception.Message }); }
}).RequireAuthorization("AdminAccess");

app.MapPut("/api/organization/memberships/{membershipId}/profile", async (string membershipId, UpdateOrganizationMemberProfileRequest request, HttpContext context, IOrganizationIdentityStore identities, AuditService audit, CancellationToken cancellationToken) =>
{
    try
    {
        var member = await identities.UpdateMemberProfileAsync(context.User.OrganizationId(), membershipId, request, cancellationToken);
        if (member is null) return Results.NotFound();
        await audit.RecordAsync(context.User, "organization.member_profile_updated", "membership", membershipId, "success", new { member.User.DisplayName, member.User.Email }, cancellationToken);
        return Results.Ok(member);
    }
    catch (ArgumentException exception) { return Results.BadRequest(new { message = exception.Message }); }
}).RequireAuthorization("AdminAccess");

app.MapPut("/api/organization/memberships/{membershipId}/local-password", async (string membershipId, UpdateLocalPasswordRequest request, HttpContext context, IOrganizationIdentityStore identities, AuditService audit, CancellationToken cancellationToken) =>
{
    try
    {
        var credential = await identities.SetLocalPasswordAsync(context.User.OrganizationId(), membershipId, request, cancellationToken);
        if (credential is null) return Results.NotFound();
        await audit.RecordAsync(context.User, "organization.local_password_updated", "membership", membershipId, "success", new { credential.Username }, cancellationToken);
        return Results.Ok(new { credential.Username, credential.PasswordChangedAtUtc });
    }
    catch (ArgumentException exception) { return Results.BadRequest(new { message = exception.Message }); }
}).RequireAuthorization("AdminAccess");

app.MapGet("/api/scenario-templates/angry-customer", async (IWebHostEnvironment environment, CancellationToken cancellationToken) =>
{
    var directory = new DirectoryInfo(environment.ContentRootPath);
    while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "README.md"))) directory = directory.Parent;
    if (directory is null) return Results.NotFound();
    var path = Path.Combine(directory.FullName, "scenarios", "handling-angry-customer.v0.1.json");
    if (!File.Exists(path)) return Results.NotFound();
    await using var stream = File.OpenRead(path);
    var template = await JsonNode.ParseAsync(stream, cancellationToken: cancellationToken);
    return Results.Ok(template);
}).RequireAuthorization("ExpertAccess");

app.MapPost("/api/scenarios/validate", (JsonNode? scenario, ScenarioValidator validator) =>
{
    if (scenario is null)
    {
        return Results.BadRequest(new ValidationResponse(false,
            [new ValidationIssue("request", "Request body must contain a scenario JSON object.")], []));
    }

    var result = validator.Validate(scenario);
    return Results.Ok(result);
}).RequireAuthorization("ExpertAccess");

app.MapPost("/api/scenario-drafts", async (CreateScenarioDraftRequest request, ScenarioDesignerService designer, CancellationToken cancellationToken) =>
{
    try
    {
        var draft = await designer.CreateAsync(request, cancellationToken);
        return draft is null
            ? Results.Conflict(new { message = "A draft with this ID already exists." })
            : Results.Created($"/api/scenario-drafts/{draft.DraftId}", draft);
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { message = exception.Message });
    }
}).RequireAuthorization("ExpertAccess");

app.MapGet("/api/scenario-drafts", async (ScenarioDesignerService designer, CancellationToken cancellationToken) =>
{
    return Results.Ok(await designer.ListAsync(cancellationToken));
}).RequireAuthorization("ExpertAccess");

app.MapGet("/api/designer/published-scenarios", async (ScenarioPublisher publisher, CancellationToken cancellationToken) =>
    Results.Ok(await publisher.ListPublishedAsync(cancellationToken))).RequireAuthorization("ExpertAccess");

app.MapPost("/api/scenario-drafts/clone", async (CloneScenarioDraftRequest request, ScenarioDesignerService designer, CancellationToken cancellationToken) =>
{
    try
    {
        var draft = await designer.CloneAsync(request, cancellationToken);
        return draft is null ? Results.NotFound() : Results.Created($"/api/scenario-drafts/{draft.DraftId}", draft);
    }
    catch (ArgumentException exception) { return Results.BadRequest(new { message = exception.Message }); }
}).RequireAuthorization("ExpertAccess");

app.MapDelete("/api/scenario-drafts/{draftId}", async (string draftId, ScenarioDesignerService designer, CancellationToken cancellationToken) =>
{
    try { return await designer.DeleteAsync(draftId, cancellationToken) ? Results.NoContent() : Results.NotFound(); }
    catch (ArgumentException exception) { return Results.BadRequest(new { message = exception.Message }); }
}).RequireAuthorization("ExpertAccess");

app.MapGet("/api/scenario-drafts/{draftId}", async (string draftId, ScenarioDesignerService designer, CancellationToken cancellationToken) =>
{
    try
    {
        var draft = await designer.GetAsync(draftId, cancellationToken);
        return draft is null ? Results.NotFound() : Results.Ok(draft);
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { message = exception.Message });
    }
}).RequireAuthorization("ExpertAccess");

app.MapPut("/api/scenario-drafts/{draftId}", async (string draftId, UpdateScenarioDraftRequest request, ScenarioDesignerService designer, CancellationToken cancellationToken) =>
{
    try
    {
        var draft = await designer.UpdateAsync(draftId, request, cancellationToken);
        return draft is null ? Results.NotFound() : Results.Ok(draft);
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { message = exception.Message });
    }
}).RequireAuthorization("ExpertAccess");

app.MapPost("/api/scenario-drafts/{draftId}/preview", async (string draftId, ScenarioDesignerService designer, CancellationToken cancellationToken) =>
{
    try
    {
        var preview = await designer.PreviewAsync(draftId, cancellationToken);
        return preview is null ? Results.NotFound() : Results.Ok(preview);
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { message = exception.Message });
    }
}).RequireAuthorization("ExpertAccess");

app.MapPost("/api/scenario-drafts/{draftId}/publish", async (string draftId, HttpContext context, ScenarioDesignerService designer, AuditService audit, CancellationToken cancellationToken) =>
{
    try
    {
        var result = await designer.PublishAsync(draftId, cancellationToken);
        return result switch
        {
            null => Results.NotFound(),
            { Status: PublishStatus.ValidationFailed } => Results.UnprocessableEntity(result),
            { Status: PublishStatus.AlreadyPublished } => Results.Conflict(result),
            _ => await PublishDraftResult(result, context, audit, cancellationToken)
        };
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { message = exception.Message });
    }
}).RequireAuthorization("ExpertAccess");

app.MapPost("/api/scenarios/publish", async (JsonNode? scenario, HttpContext context, ScenarioPublisher publisher, AuditService audit, CancellationToken cancellationToken) =>
{
    if (scenario is null)
    {
        return Results.BadRequest(new ValidationResponse(false,
            [new ValidationIssue("request", "Request body must contain a scenario JSON object.")], []));
    }

    var result = await publisher.PublishAsync(scenario, cancellationToken);
    return result.Status switch
    {
        PublishStatus.ValidationFailed => Results.UnprocessableEntity(result),
        PublishStatus.AlreadyPublished => Results.Conflict(result),
        _ => await PublishDraftResult(result, context, audit, cancellationToken)
    };
}).RequireAuthorization("ExpertAccess");

app.MapGet("/api/scenarios/{scenarioId}/versions/{version}", async (string scenarioId, string version, ScenarioPublisher publisher) =>
{
    var scenario = await publisher.GetPublishedAsync(scenarioId, version);
    return scenario is null ? Results.NotFound() : Results.Ok(scenario);
}).RequireAuthorization("ExpertAccess");

app.MapGet("/api/scenarios", async (ScenarioPublisher publisher, CancellationToken cancellationToken) =>
{
    return Results.Ok(await publisher.ListPublishedAsync(cancellationToken));
}).RequireAuthorization("TraineeAccess");

app.MapPost("/api/training-sessions", async (StartTrainingRequest request, HttpContext context, TrainingRuntime runtime, AuditService audit, CancellationToken cancellationToken) =>
{
    if (request.TraineeId != context.User.UserId()) return Results.Forbid();
    var previous = (await runtime.ListForTraineeAsync(request.TraineeId, context.User.OrganizationId(), cancellationToken))
        .FirstOrDefault(item => item.ScenarioId == request.ScenarioId);
    if (previous is not null)
        return Results.Conflict(new { message = "This scenario has already been started and cannot be started again." });
    var session = await runtime.StartAsync(request, context.User.OrganizationId(), cancellationToken);
    if (session is null) return Results.NotFound(new { message = "Published scenario version was not found." });
    await audit.RecordAsync(context.User, "training_session.started", "training_session", session.SessionId, "success", new { request.ScenarioId, request.ScenarioVersion }, cancellationToken);
    return Results.Created($"/api/training-sessions/{session.SessionId}", session);
}).RequireAuthorization("TraineeAccess");

app.MapGet("/api/training-sessions/{sessionId}", async (string sessionId, HttpContext context, TrainingRuntime runtime, CancellationToken cancellationToken) =>
{
    var session = await runtime.GetAsync(sessionId, cancellationToken);
    return session is null || session.OrganizationId != context.User.OrganizationId() || session.TraineeId != context.User.UserId() ? Results.NotFound() : Results.Ok(session);
}).RequireAuthorization("TraineeAccess");

app.MapGet("/api/training-sessions/resume", async (HttpContext context, TrainingRuntime runtime, CancellationToken cancellationToken) =>
{
    var session = await runtime.GetLatestActiveForTraineeAsync(context.User.UserId(), context.User.OrganizationId(), cancellationToken);
    return session is null ? Results.NotFound(new { message = "No active training session is available to resume." }) : Results.Ok(session);
}).RequireAuthorization("TraineeAccess");

app.MapGet("/api/training-sessions/mine", async (HttpContext context, TrainingRuntime runtime, CancellationToken cancellationToken) =>
{
    return Results.Ok(await runtime.ListForTraineeAsync(context.User.UserId(), context.User.OrganizationId(), cancellationToken));
}).RequireAuthorization("TraineeAccess");

app.MapPost("/api/training-sessions/{sessionId}/responses", async (string sessionId, SubmitTrainingResponse request, HttpContext context, TrainingRuntime runtime, AuditService audit, CancellationToken cancellationToken) =>
{
    var existing = await runtime.GetAsync(sessionId, cancellationToken);
    if (existing is null || existing.OrganizationId != context.User.OrganizationId() || existing.TraineeId != context.User.UserId()) return Results.NotFound();
    var session = await runtime.SubmitAsync(sessionId, request.Response, cancellationToken);
    if (session is null) return Results.NotFound();
    await audit.RecordAsync(context.User, "training_response.submitted", "training_session", sessionId, "success", new { session.Status, session.CurrentStateId }, cancellationToken);
    return Results.Ok(session);
}).RequireAuthorization("TraineeAccess");

app.MapGet("/api/trainer/sessions", async (string? status, HttpContext context, TrainingRuntime runtime, IOrganizationIdentityStore identities, CancellationToken cancellationToken) =>
{
    var organizationId = context.User.OrganizationId();
    var sessions = await runtime.ListAsync(status, organizationId, cancellationToken);
    var members = await identities.ListMembersAsync(organizationId, cancellationToken);
    var names = members.ToDictionary(item => item.User.UserId, item => item.User.DisplayName);
    var organizationName = (await identities.GetOrganizationAsync(organizationId, cancellationToken))?.Name ?? organizationId;
    return Results.Ok(sessions.Select(session => session with { TraineeDisplayName = names.GetValueOrDefault(session.TraineeId, session.TraineeId), OrganizationName = organizationName }));
}).RequireAuthorization("TrainerAccess");

app.MapGet("/api/trainer/sessions/{sessionId}", async (string sessionId, HttpContext context, TrainingRuntime runtime, IOrganizationIdentityStore identities, ICompletedSessionReportGenerator reports, CancellationToken cancellationToken) =>
{
    var session = await runtime.GetAsync(sessionId, cancellationToken);
    if (session is null || session.OrganizationId != context.User.OrganizationId()) return Results.NotFound();
    var members = await identities.ListMembersAsync(session.OrganizationId, cancellationToken);
    var traineeName = members.SingleOrDefault(item => item.User.UserId == session.TraineeId)?.User.DisplayName ?? session.TraineeId;
    var reviewerName = session.TrainerReview is null ? null : members.SingleOrDefault(item => item.User.UserId == session.TrainerReview.ReviewerId)?.User.DisplayName ?? session.TrainerReview.ReviewerId;
    var organizationName = (await identities.GetOrganizationAsync(session.OrganizationId, cancellationToken))?.Name ?? session.OrganizationId;
    var report = session.Status is "completed" or "completed_with_gaps"
        ? await runtime.GetCompletedReportAsync(sessionId, reports, cancellationToken: cancellationToken)
        : null;
    return Results.Ok(session with { TraineeDisplayName = traineeName, OrganizationName = organizationName, TrainerReviewerDisplayName = reviewerName, CompletedReport = report });
}).RequireAuthorization("TrainerAccess");

app.MapPost("/api/trainer/sessions/{sessionId}/completed-report/regenerate", async (string sessionId, HttpContext context, TrainingRuntime runtime, ICompletedSessionReportGenerator reports, AuditService audit, CancellationToken cancellationToken) =>
{
    var session = await runtime.GetAsync(sessionId, cancellationToken);
    if (session is null || session.OrganizationId != context.User.OrganizationId()) return Results.NotFound();
    if (session.Status is not ("completed" or "completed_with_gaps")) return Results.Conflict(new { message = "Only completed sessions have an AI report." });
    var report = await runtime.GetCompletedReportAsync(sessionId, reports, regenerate: true, cancellationToken: cancellationToken);
    await audit.RecordAsync(context.User, "training_session.completed_report.regenerated", "training_session", sessionId, "success", new { report!.GeneratedBy, report.GeneratedAtUtc }, cancellationToken);
    return Results.Ok(report);
}).RequireAuthorization("TrainerAccess");

app.MapPost("/api/trainer/sessions/{sessionId}/review", async (string sessionId, ReviewTrainingRequest request, HttpContext context, TrainingRuntime runtime, AuditService audit, CancellationToken cancellationToken) =>
{
    var result = await runtime.ReviewAsync(sessionId, request, context.User.OrganizationId(), cancellationToken);
    return result.Status switch
    {
        ReviewResultStatus.NotFound => Results.NotFound(new { message = result.Message }),
        ReviewResultStatus.NotPendingReview or ReviewResultStatus.InvalidRequest => Results.Conflict(new { message = result.Message, session = result.Session }),
        _ => await ReviewResult(result, context, audit, cancellationToken)
    };
}).RequireAuthorization("TrainerAccess");

app.MapGet("/api/reports/overview", async (HttpContext context, TrainingReportingService reporting, CancellationToken cancellationToken) =>
    Results.Ok(await reporting.GetOverviewAsync(context.User.OrganizationId(), cancellationToken))).RequireAuthorization("TrainerAccess");

app.MapGet("/api/audit-events", async (int? limit, HttpContext context, AuditService audit, IOrganizationIdentityStore identities, CancellationToken cancellationToken) =>
{
    var events = await audit.ListAsync(context.User.OrganizationId(), limit ?? 50, cancellationToken);
    var names = (await identities.ListMembersAsync(context.User.OrganizationId(), cancellationToken)).ToDictionary(item => item.User.UserId, item => item.User.DisplayName);
    return Results.Ok(events.Select(item => new { item.EventId, item.OccurredAtUtc, item.OrganizationId, item.ActorUserId, ActorDisplayName = names.GetValueOrDefault(item.ActorUserId, item.ActorUserId), item.Action, item.ResourceType, item.ResourceId, item.Outcome, item.MetadataJson }));
}).RequireAuthorization("AdminAccess");

app.MapGet("/api/evaluation-calibration/corpus", async (EvaluationCalibrationService calibration, CancellationToken cancellationToken) =>
    Results.Ok(await calibration.GetCorpusAsync(cancellationToken))).RequireAuthorization("ExpertAccess");

app.MapPost("/api/evaluation-calibration/run", async (HttpContext context, EvaluationCalibrationService calibration, AuditService audit, CancellationToken cancellationToken) =>
{
    var run = await calibration.RunAsync(cancellationToken);
    await audit.RecordAsync(context.User, "evaluation_calibration.run", "calibration_corpus", $"{run.ScenarioId}:{run.ScenarioVersion}", run.PassedCases == run.TotalCases ? "success" : "failed", new { run.TotalCases, run.PassedCases, run.PassRate }, cancellationToken);
    return Results.Ok(run);
}).RequireAuthorization("ExpertAccess");

app.Run();

static async Task<IResult> PublishDraftResult(PublishResponse result, HttpContext context, AuditService audit, CancellationToken cancellationToken)
{
    await audit.RecordAsync(context.User, "scenario.published", "scenario_version", $"{result.ScenarioId}:{result.Version}", "success", null, cancellationToken);
    return Results.Created($"/api/scenarios/{result.ScenarioId}/versions/{result.Version}", result);
}

static async Task<IResult> ReviewResult(ReviewResult result, HttpContext context, AuditService audit, CancellationToken cancellationToken)
{
    await audit.RecordAsync(context.User, "training_session.reviewed", "training_session", result.Session!.SessionId, "success", new { result.Session.TrainerReview!.Decision }, cancellationToken);
    return Results.Ok(result.Session);
}

static string[] PortalDestinations(System.Security.Claims.ClaimsPrincipal user)
{
    var destinations = new List<string>();
    if (user.IsInRole(TrainingRoles.Trainee) || user.IsInRole(TrainingRoles.Admin)) destinations.Add("/");
    if (user.IsInRole(TrainingRoles.Expert) || user.IsInRole(TrainingRoles.Admin)) destinations.Add("/designer.html");
    if (user.IsInRole(TrainingRoles.Trainer) || user.IsInRole(TrainingRoles.Admin)) { destinations.Add("/trainer.html"); destinations.Add("/reports.html"); }
    if (user.IsInRole(TrainingRoles.Admin)) { destinations.Add("/audit.html"); destinations.Add("/organization.html"); }
    return destinations.ToArray();
}

public partial class Program;
