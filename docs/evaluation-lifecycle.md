# Continuous evaluation lifecycle

```mermaid
flowchart LR
  A[Code / prompt / model change] --> B[Restore and build]
  B --> C[xUnit]
  C --> D[Load golden dataset]
  D --> E[Run application adapter]
  E --> F[Evaluate responses]
  F --> G{Quality gate}
  G -->|Pass| H[Release pipeline can continue]
  G -->|Fail| I[Block and inspect report]
  H --> J[Monitor production]
  J --> K[Review incidents and add cases]
  K --> D
```

Keep quick, deterministic checks in pull requests. Run a larger, model-backed evaluation suite before significant releases or when model/prompt versions change. Record dataset, model, prompt and evaluator versions for every run.
