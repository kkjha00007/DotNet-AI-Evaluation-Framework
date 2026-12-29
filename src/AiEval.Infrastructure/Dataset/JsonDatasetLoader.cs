using System.Text.Json;
using AiEval.Core.Interfaces;
using AiEval.Core.Models;

namespace AiEval.Infrastructure.Dataset;

public sealed class JsonDatasetLoader : IEvaluationDatasetLoader
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { PropertyNameCaseInsensitive = true };
    public async Task<IReadOnlyList<EvaluationCase>> LoadAsync(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("Evaluation dataset was not found.", path);
        await using var stream = File.OpenRead(path);
        var cases = await JsonSerializer.DeserializeAsync<List<EvaluationCase>>(stream, Options, cancellationToken)
                    ?? throw new InvalidDataException("Dataset JSON was empty or invalid.");
        if (cases.Any(x => string.IsNullOrWhiteSpace(x.Id) || string.IsNullOrWhiteSpace(x.Input) || string.IsNullOrWhiteSpace(x.ExpectedBehavior)))
            throw new InvalidDataException("Every dataset case needs id, input and expectedBehavior.");
        return cases;
    }
}
