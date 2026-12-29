using AiEval.Core.Interfaces;
using AiEval.Core.Models;
using System.Text.RegularExpressions;

namespace AiEval.Core.Evaluators;

/// <summary>Lexical baseline only. It is not a semantic relevance or factuality metric.</summary>
public sealed class KeywordCoverageEvaluator : IResponseEvaluator
{
    public string Name => "keyword_coverage";

    public Task<EvaluatorResult> EvaluateAsync(EvaluationCase testCase, AiResponse response, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var sourceTerms = testCase.ExpectedAnswerTerms.Length > 0
            ? testCase.ExpectedAnswerTerms.SelectMany(Tokens)
            : Tokens(testCase.ExpectedBehavior);
        var terms = sourceTerms.Where(x => x.Length >= 3).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

        if (terms.Length == 0)
            return Task.FromResult(new EvaluatorResult { EvaluatorName = Name, Score = 0, Passed = false, Explanation = "Expected behavior has no scorable terms." });

        var matched = terms.Count(term => response.Answer.Contains(term, StringComparison.OrdinalIgnoreCase));
        var score = (double)matched / terms.Length;

        return Task.FromResult(new EvaluatorResult
        {
            EvaluatorName = Name,
            Score = score,
            Passed = score >= 0.40,
            Explanation = $"Matched {matched}/{terms.Length} expected terms. Lexical signal only; review semantic correctness separately."
        });
    }

    internal static IEnumerable<string> Tokens(string value) =>
        Regex.Split(value.ToLowerInvariant(), @"[^\p{L}\p{N}]+").Where(x => x.Length > 0);
}

/// <summary>Checks annotated evidence terms in supplied context; it does not verify every generated claim.</summary>
public sealed class ContextEvidenceEvaluator : IResponseEvaluator
{
    public string Name => "context_evidence_coverage";

    public Task<EvaluatorResult> EvaluateAsync(EvaluationCase testCase, AiResponse response, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(testCase.Context))
            return Task.FromResult(new EvaluatorResult { EvaluatorName = Name, Score = 0, Passed = false, Explanation = "No context supplied; evidence coverage cannot be checked." });

        var terms = testCase.EvidenceTerms
            .SelectMany(KeywordCoverageEvaluator.Tokens)
            .Where(x => x.Length >= 2)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (terms.Length == 0)
            return Task.FromResult(new EvaluatorResult { EvaluatorName = Name, Score = 1, Passed = true, Explanation = "No evidence terms were annotated; context coverage is not applicable for this case." });

        var evidence = terms.Count(term => testCase.Context.Contains(term, StringComparison.OrdinalIgnoreCase));
        var score = (double)evidence / terms.Length;

        return Task.FromResult(new EvaluatorResult
        {
            EvaluatorName = Name,
            Score = score,
            Passed = score >= 0.80,
            Explanation = $"Context contains {evidence}/{terms.Length} annotated evidence terms. This is evidence coverage, not claim-level groundedness."
        });
    }
}

public sealed class ExpectedPhraseEvaluator : IResponseEvaluator
{
    public string Name => "reference_phrase";

    public Task<EvaluatorResult> EvaluateAsync(EvaluationCase testCase, AiResponse response, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(testCase.ReferenceAnswer))
            return Task.FromResult(new EvaluatorResult { EvaluatorName = Name, Score = 1, Passed = true, Explanation = "No reference answer supplied; token coverage check skipped." });

        var expected = KeywordCoverageEvaluator.Tokens(testCase.ReferenceAnswer).Where(x => x.Length >= 3).Distinct().ToArray();
        var matches = expected.Count(term => response.Answer.Contains(term, StringComparison.OrdinalIgnoreCase));
        var score = expected.Length == 0 ? 0 : (double)matches / expected.Length;

        return Task.FromResult(new EvaluatorResult
        {
            EvaluatorName = Name,
            Score = score,
            Passed = score >= 0.50,
            Explanation = $"Reference-token coverage {matches}/{expected.Length}; not exact-match correctness."
        });
    }
}
