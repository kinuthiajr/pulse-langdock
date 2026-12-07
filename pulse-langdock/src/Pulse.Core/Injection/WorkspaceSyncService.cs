using Pulse.Contracts.Contracts;
using Pulse.Contracts.Models;
using Pulse.Core.Persistence;

namespace Pulse.Core.Ingestion;

public sealed class WorkspaceSyncService(
    IPulseStore store,
    ILangdockWorkspaceClient workspaceClient,
    IngestionService ingestionService)
{
    public async Task<WorkspaceSyncResult> SyncAsync(string? knowledgeFolderId, CancellationToken ct = default)
    {
        var existingAgents = await store.GetAgentsAsync(ct);
        var remoteAgents = await workspaceClient.ListAgentsAsync(ct);

        var agentsSynced = 0;
        foreach (var remote in remoteAgents)
        {
            var match = existingAgents.FirstOrDefault(a =>
                a.Name.Equals(remote.Name, StringComparison.OrdinalIgnoreCase));

            if (match is null)
            {
                match = new AgentRecord
                {
                    Name = remote.Name.Trim(),
                    Topic = remote.Topic.Trim().ToLowerInvariant(),
                    AccessLevel = remote.AccessLevel.Trim().ToLowerInvariant(),
                    CurrentInstructions = remote.Instructions.Trim()
                };
            }
            else
            {
                match.Topic = remote.Topic.Trim().ToLowerInvariant();
                match.AccessLevel = remote.AccessLevel.Trim().ToLowerInvariant();
                match.CurrentInstructions = remote.Instructions.Trim();
            }

            await store.AddOrUpdateAgentAsync(match, ct);
            agentsSynced++;
        }

        await store.AddAuditLogAsync(new AuditLogEntry
        {
            Action = "LangdockAgentsSynced",
            Detail = $"Synced {agentsSynced} agent(s) from Langdock into store."
        }, ct);

        var filesIngested = 0;
        var duplicatesSkipped = 0;
        var conflictsFound = 0;

        if (!string.IsNullOrWhiteSpace(knowledgeFolderId))
        {
            var files = await workspaceClient.ListKnowledgeFilesAsync(knowledgeFolderId.Trim(), ct);
            foreach (var file in files)
            {
                var ingestResult = await ingestionService.IngestAsync(new IngestRequest(
                    Title: $"[Langdock Folder] {file.Name}",
                    SourceType: SourceType.PolicyDocument,
                    Topic: InferTopic(file.Name, file.Content),
                    AccessLevel: file.AccessLevel,
                    Content: file.Content
                ), ct);

                if (ingestResult.IsDuplicate)
                {
                    duplicatesSkipped++;
                }
                else
                {
                    filesIngested++;
                    conflictsFound += ingestResult.ConflictsFound;
                }
            }
        }

        return new WorkspaceSyncResult(
            AgentsSynced: agentsSynced,
            KnowledgeFilesIngested: filesIngested,
            DuplicatesSkipped: duplicatesSkipped,
            ConflictsFound: conflictsFound
        );
    }

    private static string InferTopic(string name, string content)
    {
        var combined = $"{name} {content}".ToLowerInvariant();
        if (combined.Contains("travel") || combined.Contains("hotel") || combined.Contains("reise"))
            return "travel";
        if (combined.Contains("sla") || combined.Contains("uptime"))
            return "sla";
        return "general";
    }
}