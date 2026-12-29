using AiEval.Core.Evaluators;
using AiEval.Core.Interfaces;
using AiEval.Core.Services;
using AiEval.Infrastructure.Application;
using AiEval.Infrastructure.Dataset;
using AiEval.Infrastructure.Judging;
using AiEval.Infrastructure.Reporting;

var options = ParseArgs(args);
var datasetPath = options.GetValueOrDefault("dataset", "datasets/knowledge-assistant.json");
var outputPath = options.GetValueOrDefault("output", "reports");
var useJudge = options.ContainsKey("judge");
using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(5));

var loader = new JsonDatasetLoader();
var cases = await loader.LoadAsync(datasetPath, cts.Token);
IAiApplication application;
var endpoint = Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT");
var apiKey = Environment.GetEnvironmentVariable("AZURE_OPENAI_API_KEY");
var deployment = Environment.GetEnvironmentVariable("AZURE_OPENAI_DEPLOYMENT");
if (!string.IsNullOrWhiteSpace(endpoint) && !string.IsNullOrWhiteSpace(apiKey) && !string.IsNullOrWhiteSpace(deployment))
    application = new AzureOpenAiKnowledgeAssistant(endpoint, apiKey, deployment, Environment.GetEnvironmentVariable("PROMPT_VERSION") ?? "prompt-v1");
else
{
    application = new DemoKnowledgeAssistant();
    Console.WriteLine("INFO: Azure OpenAI settings not found. Running deterministic offline demo fixtures (not model-generated output).");
}

var evaluators = new List<IResponseEvaluator> { new KeywordCoverageEvaluator(), new ContextEvidenceEvaluator(), new ExpectedPhraseEvaluator() };
if (useJudge)
{
    if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(deployment))
        throw new InvalidOperationException("--judge requires Azure OpenAI environment variables.");
    evaluators.Add(new LlmJudgeAdapter(new AzureOpenAiLlmJudge(endpoint, apiKey, deployment)));
}
var orchestrator = new EvaluationOrchestrator(application, evaluators);
var report = await orchestrator.RunAsync(cases, "1.0", cts.Token);
await new JsonHtmlReportWriter().WriteAsync(report, outputPath, cts.Token);
Console.WriteLine($"Run: {report.RunId}");
Console.WriteLine($"Cases: {report.TotalCases}; passed: {report.PassedCases}; failed: {report.FailedCases}; pass rate: {report.PassRate:P1}");
Console.WriteLine($"Quality gate: {(report.QualityGatePassed ? "PASSED" : "FAILED")}");
Console.WriteLine($"Reports: {Path.GetFullPath(outputPath)}");
if (!report.QualityGatePassed) Environment.ExitCode = 1;

static Dictionary<string, string> ParseArgs(string[] arguments)
{
    var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    for (var i = 0; i < arguments.Length; i++)
    {
        if (arguments[i] == "--judge") { result["judge"] = "true"; continue; }
        if (!arguments[i].StartsWith("--", StringComparison.Ordinal) || i + 1 >= arguments.Length)
            throw new ArgumentException($"Invalid argument: {arguments[i]}");
        result[arguments[i][2..]] = arguments[++i];
    }
    return result;
}

sealed class LlmJudgeAdapter(ILlmJudge judge) : IResponseEvaluator
{
    public string Name => "llm_judge";
    public Task<EvaluatorResult> EvaluateAsync(AiEval.Core.Models.EvaluationCase testCase, AiEval.Core.Models.AiResponse response, CancellationToken cancellationToken)
        => judge.EvaluateAsync(testCase, response, cancellationToken);
}
