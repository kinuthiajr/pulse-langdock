using Pulse.Contracts.Models;
using Pulse.Core.Persistence;

namespace Pulse.Core.Governance;

public sealed class PatchService(IPulseStore store)
{
    public async Task<ConflictCard?> ApprovePatchAsync(Guid conflictId, CancellationToken ct = default)
    {
        var conflict = await store.GetConflictAsync(conflictId, ct);
        if (conflict is null)
        {
            return null;
        }

        var agent = await store.GetAgentAsync(conflict.AgentId, ct);
        if (agent is not null)
        {
            agent.CurrentInstructions = conflict.ProposedPatch;
            await store.AddOrUpdateAgentAsync(agent, ct);
        }

        conflict.Status = "Approved";
        await store.UpdateConflictAsync(conflict, ct);

        await store.AddAuditLogAsync(new AuditLogEntry
        {
            Action = "PatchApproved",
            Detail = $"Applied patch to '{conflict.AgentName}' from source '{conflict.SourceTitle}'."
        }, ct);

        return conflict;
    }

    public async Task<ConflictCard?> DismissConflictAsync(Guid conflictId, string? reason = null, CancellationToken ct = default)
    {
        var conflict = await store.GetConflictAsync(conflictId, ct);
        if (conflict is null)
        {
            return null;
        }

        conflict.Status = "Dismissed";
        await store.UpdateConflictAsync(conflict, ct);

        await store.AddAuditLogAsync(new AuditLogEntry
        {
            Action = "ConflictDismissed",
            Detail = string.IsNullOrWhiteSpace(reason)
                ? $"Dismissed conflict on '{conflict.AgentName}' from '{conflict.SourceTitle}'."
                : $"Dismissed conflict on '{conflict.AgentName}': {reason}"
        }, ct);

        return conflict;
    }
}