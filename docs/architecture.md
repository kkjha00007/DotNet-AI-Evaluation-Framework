# Architecture

```mermaid
flowchart LR
  API[ASP.NET Core API / CLI] --> ORCH[Evaluation Orchestrator]
  DS[Versioned JSON Dataset] --> ORCH
  ORCH --> ADAPTER[AI Application Adapter]
  ADAPTER --> LLM[Azure OpenAI or Demo Fixture]
  ADAPTER --> RESP[AI Response + metadata]
  RESP --> EV[Evaluator Pipeline]
  EV --> DET[Deterministic Baseline Evaluators]
  EV --> JUDGE[Optional LLM Judge]
  EV --> REPORT[JSON + HTML Report]
  REPORT --> GATE{Quality Gate}
  GATE -->|Pass| RELEASE[CI may proceed]
  GATE -->|Fail| BLOCK[Fail CI]
  API --> TELEMETRY[Azure Monitor OpenTelemetry]
```

The framework separates the application under test (`IAiApplication`) from evaluation (`IResponseEvaluator`). Implement another adapter for a different chatbot or RAG service without changing the orchestrator. The runner uses a deterministic fixture when cloud credentials are absent to keep CI reproducible.

## Main boundaries

- **Core**: contracts, typed records, evaluators and orchestration. No Azure SDK dependency.
- **Infrastructure**: dataset loading, provider adapters, judge adapter and report output.
- **API**: HTTP boundary; orchestration remains in Core.
- **Runner**: CI-friendly CLI and exit-code quality gate.

The Azure OpenAI adapter is a minimal example. Production applications should inject their own prompt/retrieval pipeline behind `IAiApplication` rather than assuming every application has the same prompt or context model.
