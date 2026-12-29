# .NET AI Evaluation Framework

![Project cover](docs/cover.svg)

A practical .NET 8 starter framework for evaluating LLM-powered applications. It demonstrates JSON evaluation datasets, a pluggable AI application adapter, deterministic baseline evaluators, an optional Azure OpenAI judge, a CLI runner, an ASP.NET Core API, xUnit tests and GitHub Actions.

> **Verification status:** The authoring environment did not include the .NET SDK, so compilation and xUnit execution have not been verified locally. GitHub Actions is configured to build, test and run the offline evaluation suite. Do not describe CI as passing until a successful run is visible.

## Run offline

Requires the .NET 8 SDK. The offline demo uses fixed rule-based responses; it validates the pipeline, not model quality.

```bash
dotnet restore AiEvaluationFramework.sln
dotnet build AiEvaluationFramework.sln -c Release
dotnet test AiEvaluationFramework.sln -c Release
dotnet run --project src/AiEval.Runner -- --dataset datasets/knowledge-assistant.json --output reports
```

The runner writes JSON and HTML reports to `reports/` and returns exit code 1 when its quality gate fails.

## Run with Azure OpenAI

Set `AZURE_OPENAI_ENDPOINT`, `AZURE_OPENAI_API_KEY`, `AZURE_OPENAI_DEPLOYMENT` and optionally `PROMPT_VERSION`. Never commit credentials.

```bash
dotnet run --project src/AiEval.Runner -- --dataset datasets/knowledge-assistant.json --output reports --judge
```

This mode makes real model calls and can incur charges. LLM judge scores are signals, not ground truth; compare them with human-reviewed labels.

## Components

- `AiEval.Core`: contracts, models, deterministic evaluators and orchestration.
- `AiEval.Infrastructure`: JSON loader, demo/Azure adapters, optional judge and JSON/HTML report writer.
- `AiEval.Runner`: CLI and quality-gate exit code.
- `AiEval.Api`: ASP.NET Core API, Swagger and Azure Monitor OpenTelemetry.
- `AiEval.Tests`: xUnit tests.
- `datasets/`: sample golden dataset.
- `.github/workflows/`: CI and manual Azure evaluation workflows.

## Evaluator limitations

Keyword coverage and context evidence coverage are transparent lexical baselines. They do not prove semantic correctness, claim-level groundedness, context precision/recall or hallucination absence. The optional LLM judge can be biased or inconsistent. Production systems need human-reviewed cases, claim-level evidence validation, safety testing, repeated runs for non-deterministic models and risk-specific thresholds.

The sample quality gate requires an 80% pass rate and zero failed cases tagged `critical`. Treat this as a demonstration policy, not a universal standard.

## Visuals

![Architecture](docs/architecture.svg)

![Evaluation lifecycle](docs/evaluation-lifecycle.svg)

The diagrams and cover are original explanatory artwork, not screenshots of live test execution.

## Security

Never commit keys or `.env` files. Protect the sample API before exposing it beyond a trusted development network. Treat prompts, responses and source documents as potentially sensitive. Configure redaction, access and retention before using real business data.

## License

MIT. See [LICENSE](LICENSE).
