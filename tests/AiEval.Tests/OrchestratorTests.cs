using AiEval.Core.Interfaces;
using AiEval.Core.Models;
using AiEval.Core.Services;
using Xunit;

namespace AiEval.Tests;

public sealed class OrchestratorTests
{
    [Fact]
    public async Task RunAsync_CreatesReport_AndPassesQualityGate_WhenAllChecksPass()
    {
        var orchestrator = new EvaluationOrchestrator(new FakeApplication(), [new AlwaysPassEvaluator()]);
        var cases = new[] { new EvaluationCase { Id = "A", Input = "question", ExpectedBehavior = "answer", Tags = ["critical"] } };
        var report = await orchestrator.RunAsync(cases, "test-v1", CancellationToken.None);
        Assert.Equal(1, report.TotalCases);
        Assert.True(report.QualityGatePassed);
        Assert.Equal(1, report.PassRate);
    }

    [Fact]
    public async Task RunAsync_RejectsDuplicateCaseIds()
    {
        var orchestrator = new EvaluationOrchestrator(new FakeApplication(), [new AlwaysPassEvaluator()]);
        var item = new EvaluationCase { Id = "DUP", Input = "question", ExpectedBehavior = "answer" };
        await Assert.ThrowsAsync<ArgumentException>(() => orchestrator.RunAsync([item, item], "v1", CancellationToken.None));
    }

    private sealed class FakeApplication : IAiApplication
    {
        public Task<AiResponse> GenerateAsync(EvaluationCase testCase, CancellationToken cancellationToken)
            => Task.FromResult(new AiResponse { Answer = "answer", ModelVersion = "fake", PromptVersion = "fake" });
    }
    private sealed class AlwaysPassEvaluator : IResponseEvaluator
    {
        public string Name => "always_pass";
        public Task<EvaluatorResult> EvaluateAsync(EvaluationCase testCase, AiResponse response, CancellationToken cancellationToken)
            => Task.FromResult(new EvaluatorResult { EvaluatorName = Name, Score = 1, Passed = true });
    }
}
