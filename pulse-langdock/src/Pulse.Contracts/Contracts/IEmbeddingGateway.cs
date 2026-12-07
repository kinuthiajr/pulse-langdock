namespace Pulse.Contracts.Contracts;

public sealed record EmbeddingResult(float[] Vector, int TokensUsed);

public interface IEmbeddingGateway
{
    Task<EmbeddingResult> EmbedAsync(string text, CancellationToken ct = default);
}