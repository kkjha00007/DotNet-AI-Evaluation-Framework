# .NET AI Evaluation Framework

A practical, extensible starter framework for evaluating LLM-powered applications with C# and .NET 8. It separates the application under test from its evaluation pipeline and includes deterministic baseline evaluators, an optional Azure OpenAI adapter and LLM judge, JSON test datasets, reports, an ASP.NET Core API, xUnit tests and GitHub Actions.

![Framework cover](docs/cover.svg)

> **Implementation status:** The repository contains a runnable-oriented implementation and CI workflow. The authoring environment used to prepare this repository did not have the .NET SDK, so no local compilation or test run is claimed. GitHub Actions is configured to run restore, build, tests and the offline evaluation suite. Treat the project as verified only after the workflow succeeds.

## What is included

- **AiEval.Core** — contracts, models, deterministic evaluators and orchestration.
- **AiEval.Infrastructure** — JSON dataset loader, demo adapter, Azure OpenAI adapter, optional LLM judge and HTML/JSON report writer.
- **AiEval.Runner** — CLI runner with a reproducible offline mode and an optional live Azure OpenAI mode.
- **AiEval.Api** — ASP.NET Core endpoints for health and evaluation execution, plus Swagger.
- **AiEval.Tests** — xUnit tests for scoring and orchestration behavior.
- **datasets** — a small, version-controlled knowledge-assistant dataset.
- **.github/workflows** — pull-request/push CI and a manually triggered Azure OpenAI evaluation workflow.

## Prerequisites

- .NET 8 SDK
- Optional: Azure OpenAI resource and chat deployment

## Run the deterministic offline demo

From the repository root:

~~~bash
dotnet restore AiEvaluationFramework.sln
dotnet build AiEvaluationFramework.sln --configuration Release
dotnet test AiEvaluationFramework.sln --configuration Release
dotnet run --project src/AiEval.Runner -- --dataset datasets/knowledge-assistant.json --output reports
~~~

The runner writes:

- reports/evaluation-report.json
- reports/evaluation-report.html

The process exits with code 1 when the sample quality gate fails. The offline adapter returns deterministic, rule-based fixtures. It is useful for validating the pipeline shape, but it is **not** a model benchmark and its scores must not be described as LLM accuracy.

## Run with Azure OpenAI

Set environment variables without committing credentials:

~~~bash
export AZURE_OPENAI_ENDPOINT="https://YOUR-RESOURCE.openai.azure.com/"
export AZURE_OPENAI_API_KEY="YOUR-KEY"
export AZURE_OPENAI_DEPLOYMENT="YOUR-CHAT-DEPLOYMENT"
export PROMPT_VERSION="prompt-v1"

dotnet run --project src/AiEval.Runner -- --dataset datasets/knowledge-assistant.json --output reports --judge
~~~

This mode makes live model calls and may incur charges. The optional judge scores responses using a rubric. LLM judge scores are evaluation signals, not ground truth; compare them periodically with human-reviewed labels.

For production workloads, prefer managed identity / Microsoft Entra ID where your hosting setup supports it. Do not put credentials in appsettings files or source control.

## Run the API

~~~bash
dotnet run --project src/AiEval.Api
~~~

Use the Swagger URL printed by ASP.NET Core. Run an evaluation:

~~~http
POST /api/evaluations/run?dataset=knowledge-assistant.json
~~~

The API uses the deterministic demo adapter when Azure OpenAI environment variables are absent. Only JSON file names in the datasets directory are accepted.

## Evaluation signals and limitations

| Evaluator | What it measures | What it does not establish |
|---|---|---|
| keyword_coverage | Lexical overlap with annotated expected answer terms | Semantic relevance or factual correctness |
| context_evidence_coverage | Whether annotated evidence terms occur in the supplied context | Claim-level groundedness or absence of hallucinations |
| reference_phrase | Reference-answer token coverage | Semantic equivalence or factual accuracy |
| llm_judge (optional) | Rubric-based relevance and groundedness signal | Independent truth; judge bias and inconsistency remain possible |

The deterministic evaluators are intentionally transparent baselines. Do not label their scores as validated accuracy, context precision/recall, or hallucination rate. Production evaluation should add claim-level evidence annotations, human review, safety-specific checks, repeated runs for non-deterministic models and risk-based thresholds.

## Quality gate

The sample orchestration gate requires an overall case pass rate of at least 80% and zero failed cases tagged critical. These are demonstration defaults, not universal thresholds. Set thresholds according to the application's impact and risk.

## GitHub Actions

- ci.yml runs restore, build, xUnit tests and deterministic offline evaluation on pushes and pull requests to main.
- azure-openai-evaluation.yml is manually triggered. Configure repository secrets AZURE_OPENAI_ENDPOINT and AZURE_OPENAI_API_KEY, plus repository variable AZURE_OPENAI_DEPLOYMENT.

The Azure workflow can incur model API charges.

## Security and operational notes

- Never commit API keys or .env files.
- Protect the API with authentication and authorization before exposing it outside a trusted development environment.
- Prompts, responses and retrieved documents can contain sensitive information. The sample HTML/JSON report writes model answers to disk; configure redaction, access control and retention before using real company data.
- The included dataset is illustrative. Replace it with a reviewed, versioned golden dataset for your domain.
- The API sample is intended as a local demonstration. A production deployment should use a controlled dataset registry, durable result storage, rate limits, request quotas and structured telemetry.

## Architecture

See [docs/architecture.md](docs/architecture.md) and [docs/evaluation-lifecycle.md](docs/evaluation-lifecycle.md). SVG diagrams are in the docs directory.

## License

MIT. See [LICENSE](LICENSE).
