using AiEval.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AiEval.Api.Controllers;

[ApiController]
[Route("api/evaluations")]
public sealed class EvaluationsController(IEvaluationDatasetLoader loader, IEvaluationOrchestrator orchestrator, IReportWriter writer, IWebHostEnvironment environment) : ControllerBase
{
    [HttpPost("run")]
    public async Task<IActionResult> Run([FromQuery] string dataset = "knowledge-assistant.json", CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dataset) ||
            !string.Equals(dataset, Path.GetFileName(dataset), StringComparison.Ordinal) ||
            !dataset.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "Provide a dataset JSON file name only; directory traversal is not allowed." });

        var dataRoot = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "..", "..", "datasets"));
        var path = Path.Combine(dataRoot, dataset);
        var cases = await loader.LoadAsync(path, cancellationToken);
        var report = await orchestrator.RunAsync(cases, "1.0", cancellationToken);
        var output = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "..", "..", "reports"));
        await writer.WriteAsync(report, output, cancellationToken);
        return report.QualityGatePassed ? Ok(report) : StatusCode(422, report);
    }
}
