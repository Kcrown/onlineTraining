using System.Text.Json;
using System.Text.Json.Nodes;

namespace ScenarioValidation.Api.Services;

public sealed record EvaluationCalibrationCase(string Id, string StateId, string Response, int MinimumScore, int MaximumScore, IReadOnlyList<string> RequiredMetEvidence);
public sealed record EvaluationCalibrationCorpus(string SchemaVersion, string ScenarioId, string ScenarioVersion, string ReviewStatus, IReadOnlyList<EvaluationCalibrationCase> Cases);
public sealed record EvaluationCalibrationCaseResult(string Id, string StateId, bool Passed, int ActualScore, IReadOnlyList<string> FailedExpectations, AssessmentResult Assessment);
public sealed record EvaluationCalibrationRun(string ScenarioId, string ScenarioVersion, DateTimeOffset RunAtUtc, int TotalCases, int PassedCases, decimal PassRate, IReadOnlyList<EvaluationCalibrationCaseResult> Results);

public sealed class EvaluationCalibrationService(IResponseAssessor assessor, string scenarioPath, string corpusPath)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IResponseAssessor _assessor = assessor;
    private readonly string _scenarioPath = scenarioPath;
    private readonly string _corpusPath = corpusPath;

    public async Task<EvaluationCalibrationCorpus> GetCorpusAsync(CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(_corpusPath);
        return await JsonSerializer.DeserializeAsync<EvaluationCalibrationCorpus>(stream, JsonOptions, cancellationToken)
            ?? throw new InvalidOperationException("Calibration corpus is invalid.");
    }

    public async Task<EvaluationCalibrationRun> RunAsync(CancellationToken cancellationToken = default)
    {
        var corpus = await GetCorpusAsync(cancellationToken);
        await using var stream = File.OpenRead(_scenarioPath);
        var scenario = await JsonNode.ParseAsync(stream, cancellationToken: cancellationToken) as JsonObject
            ?? throw new InvalidOperationException("Scenario definition is invalid.");
        var states = scenario["states"]?.AsArray().OfType<JsonObject>().ToDictionary(item => item["id"]?.GetValue<string>() ?? "", StringComparer.Ordinal)
            ?? throw new InvalidOperationException("Scenario has no states.");
        var results = new List<EvaluationCalibrationCaseResult>();
        foreach (var testCase in corpus.Cases)
        {
            if (!states.TryGetValue(testCase.StateId, out var state)) throw new InvalidOperationException($"Calibration case '{testCase.Id}' references an unknown state.");
            var assessment = await _assessor.AssessAsync(state, testCase.Response, cancellationToken);
            var failures = new List<string>();
            if (assessment.OverallScore < testCase.MinimumScore || assessment.OverallScore > testCase.MaximumScore)
                failures.Add($"Expected score {testCase.MinimumScore}-{testCase.MaximumScore}; received {assessment.OverallScore}.");
            foreach (var evidenceId in testCase.RequiredMetEvidence ?? [])
                if (!assessment.Evidence.Any(item => item.MeasurementId == evidenceId && item.Met)) failures.Add($"Expected met evidence '{evidenceId}'.");
            results.Add(new(testCase.Id, testCase.StateId, failures.Count == 0, assessment.OverallScore, failures, assessment));
        }
        var passed = results.Count(item => item.Passed);
        return new(corpus.ScenarioId, corpus.ScenarioVersion, DateTimeOffset.UtcNow, results.Count, passed, results.Count == 0 ? 0 : Math.Round((decimal)passed / results.Count * 100, 1), results);
    }
}
