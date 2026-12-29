using System.Text;
using System.Text.Json;
using AiEval.Core.Interfaces;
using AiEval.Core.Models;

namespace AiEval.Infrastructure.Reporting;

public sealed class JsonHtmlReportWriter : IReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    public async Task WriteAsync(EvaluationRunReport report, string outputDirectory, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(outputDirectory);

        var jsonPath = Path.Combine(outputDirectory, "evaluation-report.json");
        await File.WriteAllTextAsync(jsonPath, JsonSerializer.Serialize(report, JsonOptions), cancellationToken);

        var rows = new StringBuilder();
        foreach (var result in report.Results)
        {
            var status = result.Passed ? "PASS" : "FAIL";
            rows.Append("<tr><td>").Append(E(result.CaseId))
                .Append("</td><td>").Append(E(result.Input))
                .Append("</td><td>").Append(status)
                .Append("</td><td>").Append(result.LatencyMs)
                .Append("</td><td>").Append(E(string.Join("; ", result.FailureReasons)))
                .Append("</td></tr>");
        }

        var html = $"""<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width">
<title>AI Evaluation Report</title>
<style>
body{{font:15px system-ui;margin:2rem;background:#f5f7fb;color:#172033}}
main{{max-width:1100px;margin:auto}}
.cards{{display:flex;gap:1rem;flex-wrap:wrap}}
.card{{background:white;padding:1rem 1.4rem;border-radius:12px;box-shadow:0 2px 12px #15254412}}
table{{width:100%;border-collapse:collapse;background:white;margin-top:1rem}}
td,th{{padding:.7rem;text-align:left;border-bottom:1px solid #e4e8ef;vertical-align:top}}
.pass{{color:#087443}}.fail{{color:#ba2636}}
</style>
</head>
<body><main>
<h1>AI Evaluation Report</h1>
<p>Run {E(report.RunId)} · Dataset {E(report.DatasetVersion)} · Model {E(report.ModelVersion)} · Prompt {E(report.PromptVersion)}</p>
<section class="cards">
<div class="card"><b>Total</b><h2>{report.TotalCases}</h2></div>
<div class="card"><b>Passed</b><h2 class="pass">{report.PassedCases}</h2></div>
<div class="card"><b>Failed</b><h2 class="fail">{report.FailedCases}</h2></div>
<div class="card"><b>Pass rate</b><h2>{report.PassRate:P1}</h2></div>
<div class="card"><b>Average latency</b><h2>{report.AverageLatencyMs:F0} ms</h2></div>
<div class="card"><b>Quality gate</b><h2>{(report.QualityGatePassed ? "PASSED" : "FAILED")}</h2></div>
</section>
<h2>Case results</h2>
<table><thead><tr><th>Case</th><th>Question</th><th>Status</th><th>Latency (ms)</th><th>Failure details</th></tr></thead>
<tbody>{rows}</tbody></table>
<p><small>Offline demo results use a deterministic rule-based fixture, not an LLM. Review evaluator descriptions before interpreting scores.</small></p>
</main></body></html>""";

        await File.WriteAllTextAsync(Path.Combine(outputDirectory, "evaluation-report.html"), html, cancellationToken);
    }

    private static string E(string? value) => System.Net.WebUtility.HtmlEncode(value ?? string.Empty);
}
