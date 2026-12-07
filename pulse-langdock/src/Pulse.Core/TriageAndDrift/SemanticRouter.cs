using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Pulse.Contracts.Contracts;
using Pulse.Contracts.Models;

namespace Pulse.Core.TriageAndDrift;

public sealed class SemanticRouter(IEmbeddingGateway embeddingGateway)
{
    private readonly ConcurrentDictionary<string, float[]> _vectorCache = new();

    public async Task<IReadOnlyList<(AgentRecord Agent, double Similarity)>> RankAgentsAsync(
        IReadOnlyList<AgentRecord> agents,
        ContextItem incomingItem,
        double threshold = 0.22,
        CancellationToken ct = default)
    {
        if (agents.Count == 0)
        {
            return [];
        }

        var itemDigest = $"{incomingItem.Title}\n{incomingItem.Topic}\n{incomingItem.Content}";
        var itemVector = await GetOrEmbedAsync(incomingItem.ContentHash, itemDigest, ct);

        var ranked = new List<(AgentRecord Agent, double Similarity)>();

        foreach (var agent in agents)
        {
            var agentDigest = BuildAgentDigest(agent);
            var agentHash = ComputeHash(agentDigest);
            var agentVector = await GetOrEmbedAsync(agentHash, agentDigest, ct);

            double similarity = CosineSimilarity(agentVector, itemVector);

            // Hybrid System 1 boost when explicit domain metadata matches (handles cross-lingual DACH/EN policies)
            bool exactTopicMatch =
                !string.IsNullOrWhiteSpace(incomingItem.Topic) &&
                !incomingItem.Topic.Equals("general", StringComparison.OrdinalIgnoreCase) &&
                agent.Topic.Equals(incomingItem.Topic, StringComparison.OrdinalIgnoreCase);

            if (exactTopicMatch)
            {
                similarity = Math.Min(1.0, similarity + 0.18);
            }

            if (similarity >= threshold)
            {
                ranked.Add((agent, Math.Round(similarity, 3)));
            }
        }

        return ranked
            .OrderByDescending(x => x.Similarity)
            .ToList();
    }

    private async Task<float[]> GetOrEmbedAsync(string cacheKey, string text, CancellationToken ct)
    {
        if (_vectorCache.TryGetValue(cacheKey, out var cached))
        {
            return cached;
        }

        var result = await embeddingGateway.EmbedAsync(text, ct);
        _vectorCache[cacheKey] = result.Vector;
        return result.Vector;
    }

    private static string BuildAgentDigest(AgentRecord agent)
    {
        return $"Agent: {agent.Name}\nDomain: {agent.Topic}\nAccess: {agent.AccessLevel}\nInstructions: {agent.CurrentInstructions}";
    }

    public static double CosineSimilarity(float[] a, float[] b)
    {
        int len = Math.Min(a.Length, b.Length);
        if (len == 0)
        {
            return 0.0;
        }

        double dot = 0, normA = 0, normB = 0;
        for (int i = 0; i < len; i++)
        {
            dot += a[i] * b[i];
            normA += a[i] * a[i];
            normB += b[i] * b[i];
        }

        double denom = Math.Sqrt(normA) * Math.Sqrt(normB);
        return denom == 0 ? 0.0 : dot / denom;
    }

    private static string ComputeHash(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }
}