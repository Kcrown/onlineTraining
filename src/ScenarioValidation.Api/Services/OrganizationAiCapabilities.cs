using Microsoft.Extensions.Options;

namespace ScenarioValidation.Api.Services;

public sealed record OrganizationAiCapabilities(
    string Plan,
    bool PlatformOpenAiEnabled,
    bool AiScenarioGeneration,
    bool AiCustomerSimulation,
    bool AiInteractionAssessment,
    bool AiCompletedSessionReports,
    int? MonthlyAiGenerationLimit);

public interface IOrganizationAiCapabilityService
{
    Task<OrganizationAiCapabilities> GetAsync(string organizationId, CancellationToken cancellationToken = default);
}

public sealed class OrganizationAiCapabilityService(
    IOrganizationIdentityStore identities,
    IOptions<OpenAiAssessmentOptions> openAi) : IOrganizationAiCapabilityService
{
    public async Task<OrganizationAiCapabilities> GetAsync(string organizationId, CancellationToken cancellationToken = default)
    {
        var organization = await identities.GetOrganizationAsync(organizationId, cancellationToken);
        var plan = organization?.Plan is "Basic" or "Pro" or "Enterprise" ? organization.Plan : "Basic";
        var enabled = openAi.Value.Enabled;
        var aiEnabled = enabled && plan is "Pro" or "Enterprise";
        return new OrganizationAiCapabilities(
            plan,
            enabled,
            aiEnabled,
            aiEnabled,
            aiEnabled,
            aiEnabled,
            plan == "Pro" ? 50 : plan == "Enterprise" ? null : 0);
    }
}
