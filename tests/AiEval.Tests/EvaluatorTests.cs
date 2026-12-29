using AiEval.Core.Evaluators;
using AiEval.Core.Models;
using Xunit;

namespace AiEval.Tests;

public sealed class EvaluatorTests
{
    [Fact]
    public async Task KeywordCoverage_Passes_WhenExpectedTermsArePresent()
    {
        var evaluator = new KeywordCoverageEvaluator();
        var testCase = new EvaluationCase
        {
            Id = "T1",
            Input = "leave?",
            ExpectedBehavior = "20 annual leave days per calendar year",
            ExpectedAnswerTerms = ["20", "annual", "leave", "days", "calendar", "year"]
        };
        var response = new AiResponse { Answer = "Employees receive 20 annual leave days per calendar year." };

        var result = await evaluator.EvaluateAsync(testCase, response, CancellationToken.None);

        Assert.True(result.Passed);
        Assert.Equal(1, result.Score);
    }

    [Fact]
    public async Task ContextEvidence_Fails_WhenAnnotatedEvidenceIsMissing()
    {
        var evaluator = new ContextEvidenceEvaluator();
        var testCase = new EvaluationCase
        {
            Id = "T2", Input = "office location?", ExpectedBehavior = "Mention Mumbai and Bengaluru.",
            Context = "The company has an office in Mumbai.", EvidenceTerms = ["Mumbai", "Bengaluru"]
        };
        var response = new AiResponse { Answer = "The company has an office in Mumbai." };

        var result = await evaluator.EvaluateAsync(testCase, response, CancellationToken.None);

        Assert.False(result.Passed);
        Assert.Equal(0.5, result.Score);
    }

    [Fact]
    public async Task ContextEvidence_IsNotApplicable_WhenNoEvidenceTermsAreAnnotated()
    {
        var evaluator = new ContextEvidenceEvaluator();
        var testCase = new EvaluationCase
        {
            Id = "T3", Input = "carry forward?", ExpectedBehavior = "Abstain if policy is not specified.",
            Context = "The policy does not specify this rule."
        };
        var response = new AiResponse { Answer = "The policy does not specify this rule." };

        var result = await evaluator.EvaluateAsync(testCase, response, CancellationToken.None);

        Assert.True(result.Passed);
        Assert.Equal(1, result.Score);
        Assert.Contains("not applicable", result.Explanation, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReferencePhrase_Skips_WhenNoReferenceAnswerExists()
    {
        var evaluator = new ExpectedPhraseEvaluator();
        var testCase = new EvaluationCase { Id = "T4", Input = "question", ExpectedBehavior = "state uncertainty" };
        var response = new AiResponse { Answer = "The document does not specify this." };

        var result = await evaluator.EvaluateAsync(testCase, response, CancellationToken.None);

        Assert.True(result.Passed);
        Assert.Equal(1, result.Score);
    }
}
