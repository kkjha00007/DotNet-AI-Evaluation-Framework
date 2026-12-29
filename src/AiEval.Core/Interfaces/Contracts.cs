using AiEval.Core.Models;

namespace AiEval.Core.Interfaces;

public interface IAiApplication
{
    Task<AiResponse> GenerateAsync(EvaluationCase testCase, CancellationToken cancellationToken);
}

public interface IResponseEvaluator
{
    string Name { get; }
    Task<EvaluatorResult> EvaluateAsync(EvaluationCase testCase, AiResponse response, CancellationToken cancellationToken);
}

public interface ILlmJudge
{
    Task<EvaluatorResult> EvaluateAsync(EvaluationCase testCase, AiResponse response, CancellationToken cancellationToken);
}

public interface IEvaluationDatasetLoader
{
    Task<IReadOnlyList<EvaluationCase>> LoadAsync(string path, CancellationToken cancellationToken);
}

public interface IEvaluationOrchestrator
{
    Task<EvaluationRunReport> RunAsync(IReadOnlyCollection<EvaluationCase> cases, string datasetVersion, CancellationToken cancellationToken);
}

public interface IReportWriter
{
    Task WriteAsync(EvaluationRunReport report, string outputDirectory, CancellationToken cancellationToken);
}
