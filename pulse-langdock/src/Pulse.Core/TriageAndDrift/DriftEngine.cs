using Pulse.Contracts.Contracts;
using Pulse.Contracts.Models;
using Pulse.Core.Persistence;

namespace Pulse.Core.TriageAndDrift;

public sealed class DriftEngine(IPulseStore store, ILangdockGateway gateway, SemanticRouter router)
{
    public async Task<int> EvaluateAsync(ContextItem item, CancellationToken ct = default)
    {
        var agents = await store.GetAgentsAsync(ct);
        var matchedAgents = await router.RankAgentsAsync(agents, item, threshold: 0.22, ct);

        if (matchedAgents.Count == 0)
        {
            await store.AddAuditLogAsync(new AuditLogEntry
            {
                Action = "System1Skipped",
                Detail = $"No semantically matched agents for '{item.Title}' (0 reasoning tokens spent)."
            }, ct);

            return 0;
        }

        var createdCount = 0;

        foreach (var (agent, similarity) in matchedAgents)
        {
            var naiveTokens = Math.Max(500, (agent.CurrentInstructions.Length + item.Content.Length) / 2);
            var analysis = await gateway.CheckContradictionAsync(agent, item, ct);

            var hasPermissionMismatch =
                item.AccessLevel.Equals("restricted", StringComparison.OrdinalIgnoreCase) &&
                agent.AccessLevel.Equals("internal", StringComparison.OrdinalIgnoreCase);

            await store.AddTokenUsageAsync(analysis.TokensUsed, naiveTokens, ct);

            if (analysis.HasContradiction || hasPermissionMismatch)
            {
                var severity = hasPermissionMismatch ? "Critical" : analysis.Severity;
                var actualFact = hasPermissionMismatch
                    ? $"{analysis.ActualFact} Source '{item.Title}' is restricted, creating a permission blind spot for '{agent.Name}'."
                    : analysis.ActualFact;

                var conflict = new ConflictCard
                {
                    AgentId = agent.Id,
                    AgentName = agent.Name,
                    SourceTitle = item.Title,
                    Severity = severity,
                    AgentSays = string.IsNullOrWhiteSpace(analysis.AgentSays)
                        ? agent.CurrentInstructions
                        : analysis.AgentSays,
                    ActualFact = actualFact,
                    VerbatimQuote = analysis.VerbatimQuote,
                    ProposedPatch = string.IsNullOrWhiteSpace(analysis.ProposedPatch)
                        ? agent.CurrentInstructions
                        : analysis.ProposedPatch,
                    Status = "Pending",
                    TokensUsed = analysis.TokensUsed,
                    NaiveTokensSaved = Math.Max(0, naiveTokens - analysis.TokensUsed)
                };

                await store.AddConflictAsync(conflict, ct);
                createdCount++;

                await store.AddAuditLogAsync(new AuditLogEntry
                {
                    Action = "ConflictDetected",
                    Detail = $"[{severity}] Drift on '{agent.Name}' (sim: {similarity:F2}) from '{item.Title}' ({analysis.TokensUsed} tokens used)."
                }, ct);
            }
            else
            {
                await store.AddAuditLogAsync(new AuditLogEntry
                {
                    Action = "NoConflict",
                    Detail = $"Checked '{agent.Name}' (sim: {similarity:F2}) against '{item.Title}' — consistent ({analysis.TokensUsed} tokens used)."
                }, ct);
            }
        }

        return createdCount;
    }
}