// Pulse.Core/Persistence/IPulseStore.cs
using Pulse.Contracts.Models;

namespace Pulse.Core.Persistence;

public interface IPulseStore
{
    Task<IReadOnlyList<AgentRecord>> GetAgentsAsync(CancellationToken ct = default);
    Task<AgentRecord?> GetAgentAsync(Guid agentId, CancellationToken ct = default);
    Task AddOrUpdateAgentAsync(AgentRecord agent, CancellationToken ct = default);

    Task<ContextItem?> FindContextByHashAsync(string contentHash, CancellationToken ct = default);
    Task AddContextItemAsync(ContextItem item, CancellationToken ct = default);
    Task<IReadOnlyList<ContextItem>> GetContextHistoryAsync(CancellationToken ct = default);

    Task<IReadOnlyList<ScenarioTemplate>> GetScenarioTemplatesAsync(CancellationToken ct = default);

    Task AddConflictAsync(ConflictCard conflict, CancellationToken ct = default);
    Task<IReadOnlyList<ConflictCard>> GetConflictsAsync(CancellationToken ct = default);
    Task<ConflictCard?> GetConflictAsync(Guid conflictId, CancellationToken ct = default);
    Task UpdateConflictAsync(ConflictCard conflict, CancellationToken ct = default);

    Task AddAuditLogAsync(AuditLogEntry entry, CancellationToken ct = default);
    Task<IReadOnlyList<AuditLogEntry>> GetAuditLogsAsync(CancellationToken ct = default);

    Task AddTokenUsageAsync(int tokensUsed, int naiveTokensBaseline, CancellationToken ct = default);
    Task<(int TokensUsed, int NaiveTokensBaseline)> GetTokenTotalsAsync(CancellationToken ct = default);

    Task ResetAsync(CancellationToken ct = default);
}