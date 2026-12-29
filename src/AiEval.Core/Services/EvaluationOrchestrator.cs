using AiEval.Core.Interfaces;
using AiEval.Core.Models;

namespace AiEval.Core.Services;

public sealed class EvaluationOrchestrator(
    IAiApplication application,
    IEnumerable<IResponseEvaluator> evaluators) : IEvaluationOrchestrator
{
    public async Task<EvaluationRunReport> RunAsync(
        IReadOnlyCollection<EvaluationCase> cases,
        string datasetVersion,
        CancellationToken cancellationToken)
    {
        if (cases.Count == 0)
            throw new ArgumentException("The evaluation dataset is empty.", nameof(cases));

        var evaluatorList = evaluators.ToArray();
        if (evaluatorList.Length == 0)
            throw new ArgumentException("At least one evaluator must be registered.", nameof(evaluators));

        var duplicate = cases
            .GroupBy(x => x.Id, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
            throw new ArgumentException($"Duplicate evaluation case ID: {duplicate.Key}", nameof(cases));

        var started = DateTimeOffset.UtcNow;
        var results = new List<EvaluationResult>(cases.Count);

        foreach (var testCase in cases)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var response = await application.GenerateAsync(testCase, cancellationToken);
            var checks = new List<EvaluatorResult>(evaluatorList.Length);

            foreach (var evaluator in evaluatorList)
                checks.Add(await evaluator.EvaluateAsync(testCase, response, cancellationToken));

            var failures = checks
                .Where(check => !check.Passed)
                .Select(check => $"{check.EvaluatorName}: {check.Explanation}")
                .ToArray();

            results.Add(new EvaluationResult
            {
                CaseId = testCase.Id,
                Input = testCase.Input,
                Answer = response.Answer,
                ModelVersion = response.ModelVersion,
                PromptVersion = response.PromptVersion,
                LatencyMs = response.LatencyMs,
                Evaluators = checks,
                Passed = failures.Length == 0,
                FailureReasons = failures
            });
        }

        var completed = DateTimeOffset.UtcNow;
        var criticalFailures = cases
            .Join(results, testCase => testCase.Id, result => result.CaseId,
                (testCase, result) => new { testCase, result })
            .Any(item => item.testCase.Tags.Contains("critical", StringComparer.OrdinalIgnoreCase)
                         && !item.result.Passed);
        var passRate = (double)results.Count(result => result.Passed) / results.Count;
        var modelVersions = results.Select(result => result.ModelVersion)
            .Distinct(StringComparer.Ordinal).Take(2).ToArray();
        var promptVersions = results.Select(result => result.PromptVersion)
            .Distinct(StringComparer.Ordinal).Take(2).ToArray();

        return new EvaluationRunReport
        {
            RunId = $"run-{started:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..28],
            StartedAtUtc = started,
            CompletedAtUtc = completed,
            DatasetVersion = datasetVersion,
            ModelVersion = modelVersions.Length == 1 ? modelVersions[0] : "mixed",
            PromptVersion = promptVersions.Length == 1 ? promptVersions[0] : "mixed",
            Results = results,
            QualityGatePassed = passRate >= 0.80 && !criticalFailures
        };
    }
}
