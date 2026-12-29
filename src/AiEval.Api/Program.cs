using AiEval.Core.Evaluators;
using AiEval.Core.Interfaces;
using AiEval.Core.Services;
using AiEval.Infrastructure.Application;
using AiEval.Infrastructure.Dataset;
using AiEval.Infrastructure.Reporting;
using Azure.Monitor.OpenTelemetry.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenTelemetry().UseAzureMonitor();
builder.Services.AddSingleton<IEvaluationDatasetLoader, JsonDatasetLoader>();
builder.Services.AddSingleton<IReportWriter, JsonHtmlReportWriter>();
builder.Services.AddSingleton<IResponseEvaluator, KeywordCoverageEvaluator>();
builder.Services.AddSingleton<IResponseEvaluator, ContextEvidenceEvaluator>();
builder.Services.AddSingleton<IResponseEvaluator, ExpectedPhraseEvaluator>();

builder.Services.AddSingleton<IAiApplication>(_ =>
{
    var endpoint = Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT");
    var key = Environment.GetEnvironmentVariable("AZURE_OPENAI_API_KEY");
    var deployment = Environment.GetEnvironmentVariable("AZURE_OPENAI_DEPLOYMENT");

    return !string.IsNullOrWhiteSpace(endpoint)
           && !string.IsNullOrWhiteSpace(key)
           && !string.IsNullOrWhiteSpace(deployment)
        ? new AzureOpenAiKnowledgeAssistant(
            endpoint, key, deployment,
            Environment.GetEnvironmentVariable("PROMPT_VERSION") ?? "prompt-v1")
        : new DemoKnowledgeAssistant();
});

builder.Services.AddScoped<IEvaluationOrchestrator, EvaluationOrchestrator>();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

app.Run();
