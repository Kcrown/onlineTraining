namespace ScenarioValidation.Api.Services;

public sealed record CompetencyMetric(string MeasurementId, int EvidenceCount, int MetCount, decimal MetRate);
public sealed record ScenarioMetric(string ScenarioId, string ScenarioName, int SessionCount, int CompletedCount, int NeedsReviewCount, decimal CompletionRate, decimal? AverageLatestScore);
public sealed record TraineeMetric(string TraineeId, int SessionCount, int CompletedCount, int NeedsReviewCount, int ReviewedCount, decimal? AverageLatestScore);
public sealed record TrainingReportOverview(int TotalSessions, int ActiveSessions, int CompletedSessions, int NeedsReviewSessions, int ReviewedSessions, decimal CompletionRate, decimal? AverageLatestScore, IReadOnlyList<CompetencyMetric> Competencies, IReadOnlyList<ScenarioMetric> Scenarios, IReadOnlyList<TraineeMetric> Trainees);

public sealed class TrainingReportingService(ITrainingSessionStore store)
{
    private readonly ITrainingSessionStore _store = store;

    public async Task<TrainingReportOverview> GetOverviewAsync(string? organizationId = null, CancellationToken cancellationToken = default)
    {
        var sessions = (await _store.ListAsync(cancellationToken))
            .Where(session => string.IsNullOrWhiteSpace(organizationId) || string.Equals(session.OrganizationId, organizationId, StringComparison.Ordinal))
            .ToList();
        var total = sessions.Count;
        var completed = sessions.Count(session => IsCompletionStatus(session.Status));
        var scores = sessions.Where(session => session.LatestScore.HasValue).Select(session => session.LatestScore!.Value).ToList();
        var competencies = sessions.SelectMany(session => session.Interactions ?? [])
            .Where(interaction => interaction.Assessment is not null).SelectMany(interaction => interaction.Assessment!.Evidence)
            .GroupBy(evidence => evidence.MeasurementId)
            .Select(group => new CompetencyMetric(group.Key, group.Count(), group.Count(item => item.Met), Percentage(group.Count(item => item.Met), group.Count())))
            .OrderBy(metric => metric.MeasurementId).ToList();
        var scenarios = sessions.GroupBy(session => new { Id = session.Definition["scenario"]?["id"]?.GetValue<string>() ?? "UNKNOWN", Name = session.Definition["scenario"]?["name"]?.GetValue<string>() ?? "Unnamed scenario" })
            .Select(group =>
            {
                var groupScores = group.Where(item => item.LatestScore.HasValue).Select(item => item.LatestScore!.Value).ToList();
                return new ScenarioMetric(group.Key.Id, group.Key.Name, group.Count(), group.Count(item => IsCompletionStatus(item.Status)), group.Count(item => item.Status == "needs_review"), Percentage(group.Count(item => IsCompletionStatus(item.Status)), group.Count()), Average(groupScores));
            }).OrderBy(metric => metric.ScenarioName).ToList();
        var trainees = sessions.GroupBy(session => session.TraineeId)
            .Select(group =>
            {
                var groupScores = group.Where(item => item.LatestScore.HasValue).Select(item => item.LatestScore!.Value).ToList();
                return new TraineeMetric(group.Key, group.Count(), group.Count(item => IsCompletionStatus(item.Status)), group.Count(item => item.Status == "needs_review"), group.Count(item => item.Status == "reviewed"), Average(groupScores));
            }).OrderBy(metric => metric.TraineeId).ToList();

        return new(total, sessions.Count(session => session.Status == "active"), completed, sessions.Count(session => session.Status == "needs_review"), sessions.Count(session => session.Status == "reviewed"), Percentage(completed, total), Average(scores), competencies, scenarios, trainees);
    }

    private static decimal Percentage(int numerator, int denominator) => denominator == 0 ? 0 : Math.Round((decimal)numerator / denominator * 100, 1);
    private static decimal? Average(IReadOnlyCollection<int> values) => values.Count == 0 ? null : Math.Round((decimal)values.Average(), 1);
    private static bool IsCompletionStatus(string status) => status is "completed" or "completed_with_gaps";
}
