using System.Net.Http.Json;
using System.Text.Json;
using Pulse.Contracts.Contracts;

namespace Pulse.Langdock;

public sealed class MockEmbeddingGateway : IEmbeddingGateway
{
    private const int Dimensions = 128;

    public Task<EmbeddingResult> EmbedAsync(string text, CancellationToken ct = default)
    {
        var vector = new float[Dimensions];
        var normalized = text.ToLowerInvariant();

        // Character 3-gram hashing captures shared stems and multilingual cognates without synonym lists
        for (int i = 0; i <= normalized.Length - 3; i++)
        {
            var span = normalized.AsSpan(i, 3);
            if (char.IsWhiteSpace(span[0]) && char.IsWhiteSpace(span[2]))
            {
                continue;
            }

            uint hash = 2166136261u;
            foreach (char ch in span)
            {
                hash ^= ch;
                hash *= 16777619u;
            }

            int bucket = (int)(hash % Dimensions);
            float sign = ((hash >> 31) == 0) ? 1f : -1f;
            vector[bucket] += sign;
        }

        NormalizeInPlace(vector);
        return Task.FromResult(new EmbeddingResult(vector, TokensUsed: 0));
    }

    private static void NormalizeInPlace(float[] vec)
    {
        double sumSq = 0;
        for (int i = 0; i < vec.Length; i++)
        {
            sumSq += vec[i] * vec[i];
        }

        if (sumSq <= 0)
        {
            return;
        }

        float invNorm = (float)(1.0 / Math.Sqrt(sumSq));
        for (int i = 0; i < vec.Length; i++)
        {
            vec[i] *= invNorm;
        }
    }
}

public sealed class HttpLangdockEmbeddingGateway(HttpClient httpClient, LangdockOptions options) : IEmbeddingGateway
{
    public async Task<EmbeddingResult> EmbedAsync(string text, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new InvalidOperationException(
                "Langdock:ApiKey is missing. Set it via dotnet user-secrets or set Langdock:UseMockGateway to true.");
        }

        var payload = new
        {
            model = options.EmbeddingModel,
            input = text.Length > 6000 ? text[..6000] : text
        };

        using var response = await httpClient.PostAsJsonAsync("embeddings", payload, ct);
        response.EnsureSuccessStatusCode();

        using var doc = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(ct),
            cancellationToken: ct);

        var embeddingArray = doc.RootElement
            .GetProperty("data")[0]
            .GetProperty("embedding");

        var vector = new float[embeddingArray.GetArrayLength()];
        int idx = 0;
        foreach (var val in embeddingArray.EnumerateArray())
        {
            vector[idx++] = val.GetSingle();
        }

        int tokensUsed = doc.RootElement.TryGetProperty("usage", out var usage) &&
                         usage.TryGetProperty("total_tokens", out var total)
            ? total.GetInt32()
            : 0;

        return new EmbeddingResult(vector, tokensUsed);
    }
}