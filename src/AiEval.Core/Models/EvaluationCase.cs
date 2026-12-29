namespace AiEval.Core.Models;

public sealed record EvaluationCase
{
    public required string Id { get; init; }
    public required string Input { get; init; }
    public string? Context { get; init; }
    public required string ExpectedBehavior { get; init; }
    public string? ReferenceAnswer { get; init; }
    public string[] Tags { get; init; } = [];
    /// <summary>Expected answer terms used by the transparent lexical baseline.</summary>
    public string[] ExpectedAnswerTerms { get; init; } = [];
    /// <summary>Evidence terms that must exist in supplied context; leave empty when evidence coverage is not applicable.</summary>
    public string[] EvidenceTerms { get; init; } = [];
}

public sealed record AiResponse
{
    public required string Answer { get; init; }
    public string ModelVersion { get; init; } = "stub-v1";
    public string PromptVersion { get; init; } = "prompt-v1";
    public long LatencyMs { get; init; }
    public int? InputTokens { get; init; }
    public int? OutputTokens { get; init; }
}

public sealed record EvaluatorResult
{
    public required string EvaluatorName { get; init; }
    public double Score { get; init; }
    public bool Passed { get; init; }
    public string Explanation { get; init; } = string.Empty;
}

public sealed record EvaluationResult
{
    public required string CaseId { get; init; }
    public required string Input { get; init; }
    public required string Answer { get; init; }
    public required string ModelVersion { get; init; }
    public required string PromptVersion { get; init; }
    public long LatencyMs { get; init; }
    public IReadOnlyList<EvaluatorResult> Evaluators { get; init; } = [];
    public bool Passed { get; init; }
    public IReadOnlyList<string> FailureReasons { get; init; } = [];
}

public sealed record EvaluationRunReport
{
    public required string RunId { get; init; }
    public required DateTimeOffset StartedAtUtc { get; init; }
    public required DateTimeOffset CompletedAtUtc { get; init; }
    public required string DatasetVersion { get; init; }
    public required string ModelVersion { get; init; }
    public required string PromptVersion { get; init; }
    public required IReadOnlyList<EvaluationResult> Results { get; init; }
    public int TotalCases => Results.Count;
    public int PassedCases => Results.Count(x => x.Passed);
    public int FailedCases => TotalCases - PassedCases;
    public double PassRate => TotalCases == 0 ? 0 : (double)PassedCases / TotalCases;
    public double AverageLatencyMs => TotalCases == 0 ? 0 : Results.Average(x => x.LatencyMs);
    public bool QualityGatePassed { get; init; }
}
