using System.Security.Cryptography;
using System.Text;
using Pulse.Contracts.Contracts;
using Pulse.Contracts.Models;
using Pulse.Core.Persistence;
using Pulse.Core.TriageAndDrift;

namespace Pulse.Core.Ingestion;

public sealed class IngestionService(IPulseStore store, DriftEngine driftEngine)
{
    public async Task<IngestResult> IngestAsync(IngestRequest request, CancellationToken ct = default)
    {
        var normalizedTopic = string.IsNullOrWhiteSpace(request.Topic)
            ? "general"
            : request.Topic.Trim().ToLowerInvariant();

        var normalizedAccess = string.IsNullOrWhiteSpace(request.AccessLevel)
            ? "internal"
            : request.AccessLevel.Trim().ToLowerInvariant();

        var trimmedContent = request.Content.Trim();
        var hash = ComputeSha256($"{normalizedTopic}:{trimmedContent}");

        var existing = await store.FindContextByHashAsync(hash, ct);
        if (existing is not null)
        {
            await store.AddAuditLogAsync(new AuditLogEntry
            {
                Action = "Deduplicated",
                Detail = $"Skipped duplicate '{request.Title}' (0 LLM tokens spent)."
            }, ct);

            return new IngestResult(existing, IsDuplicate: true, ConflictsFound: 0);
        }

        var item = new ContextItem
        {
            Title = request.Title.Trim(),
            SourceType = request.SourceType,
            Topic = normalizedTopic,
            AccessLevel = normalizedAccess,
            Content = trimmedContent,
            ContentHash = hash
        };

        await store.AddContextItemAsync(item, ct);
        await store.AddAuditLogAsync(new AuditLogEntry
        {
            Action = "Ingested",
            Detail = $"Ingested {item.SourceType} '{item.Title}' (topic: {item.Topic}, access: {item.AccessLevel})."
        }, ct);

        var conflictsCreated = await driftEngine.EvaluateAsync(item, ct);
        return new IngestResult(item, IsDuplicate: false, ConflictsFound: conflictsCreated);
    }

    private static string ComputeSha256(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }
}