// Pulse.Core/Persistence/InMemoryPulseStore.cs
using System.Collections.Concurrent;
using Pulse.Contracts.Models;

namespace Pulse.Core.Persistence;

public sealed class InMemoryPulseStore : IPulseStore
{
    public ConcurrentDictionary<Guid, AgentRecord> Agents { get; } = new();
    public ConcurrentDictionary<string, ContextItem> ContextByHash { get; } = new();
    public List<ContextItem> ContextHistory { get; } = [];
    public List<ConflictCard> Conflicts { get; } = [];
    public List<AuditLogEntry> AuditLogs { get; } = [];
    public int TotalTokensUsed { get; set; }
    public int TotalNaiveTokensBaseline { get; set; }
    public object SyncRoot { get; } = new();

    public InMemoryPulseStore()
    {
        SeedDefaultAgents();
    }

    public void SeedDefaultAgents()
    {
        Agents.Clear();

        var travelAgent = new AgentRecord
        {
            Name = "Employee Travel & Expense Assistant",
            Topic = "travel",
            AccessLevel = "internal",
            CurrentInstructions = "Employees may book hotels up to EUR 150 per night in European cities."
        };

        var slaAgent = new AgentRecord
        {
            Name = "Customer SLA & Support Assistant",
            Topic = "sla",
            AccessLevel = "internal",
            CurrentInstructions = "Enterprise SLA guarantees 99.95% monthly uptime with 2-hour P1 response."
        };

        Agents[travelAgent.Id] = travelAgent;
        Agents[slaAgent.Id] = slaAgent;
    }

    public Task<IReadOnlyList<AgentRecord>> GetAgentsAsync(CancellationToken ct = default)
    {
        lock (SyncRoot)
        {
            return Task.FromResult<IReadOnlyList<AgentRecord>>(Agents.Values.ToList());
        }
    }

    private readonly List<ScenarioTemplate> _scenarios = [.. DefaultScenarios.Create()];

    public Task<IReadOnlyList<ScenarioTemplate>> GetScenarioTemplatesAsync(CancellationToken ct = default)
    => Task.FromResult<IReadOnlyList<ScenarioTemplate>>(_scenarios.ToList());

    public Task<AgentRecord?> GetAgentAsync(Guid agentId, CancellationToken ct = default)
    {
        Agents.TryGetValue(agentId, out var agent);
        return Task.FromResult(agent);
    }

    public Task AddOrUpdateAgentAsync(AgentRecord agent, CancellationToken ct = default)
    {
        lock (SyncRoot)
        {
            Agents[agent.Id] = agent;
        }
        return Task.CompletedTask;
    }

    public Task<ContextItem?> FindContextByHashAsync(string contentHash, CancellationToken ct = default)
    {
        lock (SyncRoot)
        {
            ContextByHash.TryGetValue(contentHash, out var item);
            return Task.FromResult(item);
        }
    }

    public Task AddContextItemAsync(ContextItem item, CancellationToken ct = default)
    {
        lock (SyncRoot)
        {
            ContextByHash[item.ContentHash] = item;
            ContextHistory.Add(item);
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ContextItem>> GetContextHistoryAsync(CancellationToken ct = default)
    {
        lock (SyncRoot)
        {
            return Task.FromResult<IReadOnlyList<ContextItem>>(
                ContextHistory.OrderByDescending(x => x.CreatedAtUtc).ToList());
        }
    }

    public Task AddConflictAsync(ConflictCard conflict, CancellationToken ct = default)
    {
        lock (SyncRoot)
        {
            Conflicts.Add(conflict);
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ConflictCard>> GetConflictsAsync(CancellationToken ct = default)
    {
        lock (SyncRoot)
        {
            return Task.FromResult<IReadOnlyList<ConflictCard>>(
                Conflicts.OrderByDescending(x => x.CreatedAtUtc).ToList());
        }
    }

    public Task<ConflictCard?> GetConflictAsync(Guid conflictId, CancellationToken ct = default)
    {
        lock (SyncRoot)
        {
            var conflict = Conflicts.FirstOrDefault(x => x.Id == conflictId);
            return Task.FromResult(conflict);
        }
    }

    public Task UpdateConflictAsync(ConflictCard conflict, CancellationToken ct = default)
    {
        lock (SyncRoot)
        {
            var idx = Conflicts.FindIndex(x => x.Id == conflict.Id);
            if (idx >= 0)
            {
                Conflicts[idx] = conflict;
            }
        }
        return Task.CompletedTask;
    }

    public Task AddAuditLogAsync(AuditLogEntry entry, CancellationToken ct = default)
    {
        lock (SyncRoot)
        {
            AuditLogs.Add(entry);
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<AuditLogEntry>> GetAuditLogsAsync(CancellationToken ct = default)
    {
        lock (SyncRoot)
        {
            return Task.FromResult<IReadOnlyList<AuditLogEntry>>(
                AuditLogs.OrderByDescending(x => x.TimestampUtc).ToList());
        }
    }

    public Task AddTokenUsageAsync(int tokensUsed, int naiveTokensBaseline, CancellationToken ct = default)
    {
        lock (SyncRoot)
        {
            TotalTokensUsed += tokensUsed;
            TotalNaiveTokensBaseline += naiveTokensBaseline;
        }
        return Task.CompletedTask;
    }

    public Task<(int TokensUsed, int NaiveTokensBaseline)> GetTokenTotalsAsync(CancellationToken ct = default)
    {
        lock (SyncRoot)
        {
            return Task.FromResult((TotalTokensUsed, TotalNaiveTokensBaseline));
        }
    }

    public Task ResetAsync(CancellationToken ct = default)
    {
        lock (SyncRoot)
        {
            ContextByHash.Clear();
            ContextHistory.Clear();
            Conflicts.Clear();
            AuditLogs.Clear();
            TotalTokensUsed = 0;
            TotalNaiveTokensBaseline = 0;
            SeedDefaultAgents();
        }
        return Task.CompletedTask;
    }
}