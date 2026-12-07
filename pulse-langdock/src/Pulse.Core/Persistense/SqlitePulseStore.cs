// Pulse.Core/Persistence/SqlitePulseStore.cs
using Microsoft.EntityFrameworkCore;
using Pulse.Contracts.Models;

namespace Pulse.Core.Persistence;

public sealed class SqlitePulseStore(IDbContextFactory<PulseDbContext> factory) : IPulseStore
{
    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        await db.Database.EnsureCreatedAsync(ct);

        if (!await db.Agents.AnyAsync(ct))
        {
            await SeedDefaultAgentsAsync(db, ct);
            await db.SaveChangesAsync(ct);
        }

       
        if (!await db.Agents.AnyAsync(ct))
        {
            await SeedDefaultAgentsAsync(db, ct);
        }

        if (!await db.ScenarioTemplates.AnyAsync(ct))
        {
            db.ScenarioTemplates.AddRange(DefaultScenarios.Create());
        }

        if (db.ChangeTracker.HasChanges())
        {
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task<IReadOnlyList<ScenarioTemplate>> GetScenarioTemplatesAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.ScenarioTemplates
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<AgentRecord>> GetAgentsAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Agents.AsNoTracking().ToListAsync(ct);
    }

    public async Task<AgentRecord?> GetAgentAsync(Guid agentId, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Agents.FirstOrDefaultAsync(x => x.Id == agentId, ct);
    }

    public async Task AddOrUpdateAgentAsync(AgentRecord agent, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var existing = await db.Agents.FirstOrDefaultAsync(x => x.Id == agent.Id, ct);

        if (existing is null)
        {
            db.Agents.Add(agent);
        }
        else
        {
            existing.Name = agent.Name;
            existing.Topic = agent.Topic;
            existing.AccessLevel = agent.AccessLevel;
            existing.CurrentInstructions = agent.CurrentInstructions;
        }

        await db.SaveChangesAsync(ct);
    }
    

    public async Task<ContextItem?> FindContextByHashAsync(string contentHash, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.ContextItems.AsNoTracking()
            .FirstOrDefaultAsync(x => x.ContentHash == contentHash, ct);
    }

    public async Task AddContextItemAsync(ContextItem item, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        db.ContextItems.Add(item);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<ContextItem>> GetContextHistoryAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.ContextItems.AsNoTracking()
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(ct);
    }

    public async Task AddConflictAsync(ConflictCard conflict, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        db.Conflicts.Add(conflict);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<ConflictCard>> GetConflictsAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Conflicts.AsNoTracking()
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(ct);
    }

    public async Task<ConflictCard?> GetConflictAsync(Guid conflictId, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Conflicts.FirstOrDefaultAsync(x => x.Id == conflictId, ct);
    }

    public async Task UpdateConflictAsync(ConflictCard conflict, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        db.Conflicts.Update(conflict);
        await db.SaveChangesAsync(ct);
    }

    public async Task AddAuditLogAsync(AuditLogEntry entry, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        db.AuditLogs.Add(entry);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<AuditLogEntry>> GetAuditLogsAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.AuditLogs.AsNoTracking()
            .OrderByDescending(x => x.TimestampUtc)
            .ToListAsync(ct);
    }

    public async Task AddTokenUsageAsync(int tokensUsed, int naiveTokensBaseline, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var counter = await db.TokenCounters.FirstOrDefaultAsync(x => x.Id == 1, ct);
        if (counter is null)
        {
            counter = new TokenCounterState { Id = 1 };
            db.TokenCounters.Add(counter);
        }

        counter.TotalTokensUsed += tokensUsed;
        counter.TotalNaiveTokensBaseline += naiveTokensBaseline;
        await db.SaveChangesAsync(ct);
    }

    public async Task<(int TokensUsed, int NaiveTokensBaseline)> GetTokenTotalsAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var counter = await db.TokenCounters.AsNoTracking().FirstOrDefaultAsync(x => x.Id == 1, ct);
        return (counter?.TotalTokensUsed ?? 0, counter?.TotalNaiveTokensBaseline ?? 0);
    }

    public async Task ResetAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        db.Conflicts.RemoveRange(db.Conflicts);
        db.ContextItems.RemoveRange(db.ContextItems);
        db.AuditLogs.RemoveRange(db.AuditLogs);
        db.Agents.RemoveRange(db.Agents);

        var counter = await db.TokenCounters.FirstOrDefaultAsync(x => x.Id == 1, ct);
        if (counter is not null)
        {
            counter.TotalTokensUsed = 0;
            counter.TotalNaiveTokensBaseline = 0;
        }

        if (!await db.ScenarioTemplates.AnyAsync(ct))
        {
            db.ScenarioTemplates.AddRange(DefaultScenarios.Create());
            await db.SaveChangesAsync(ct);
        }

        await SeedDefaultAgentsAsync(db, ct);
        await db.SaveChangesAsync(ct);
    }


    private static async Task SeedDefaultAgentsAsync(PulseDbContext db, CancellationToken ct)
    {
        await db.Agents.AddRangeAsync(
        [
            new AgentRecord
            {
                Name = "Employee Travel & Expense Assistant",
                Topic = "travel",
                AccessLevel = "internal",
                CurrentInstructions = "Employees may book hotels up to EUR 150 per night in European cities."
            },
            new AgentRecord
            {
                Name = "Customer SLA & Support Assistant",
                Topic = "sla",
                AccessLevel = "internal",
                CurrentInstructions = "Enterprise SLA guarantees 99.95% monthly uptime with 2-hour P1 response."
            },

            new AgentRecord
            {
                
                Name = "Data Compliance & Privacy Agent",
                Topic = "compliance",
                AccessLevel = "internal",
                CurrentInstructions = "Inform customers and internal teams that support chat prompts and outputs are retained for 90 days."
            },
            new AgentRecord
            {
                
                Name = "Enterprise Sales & Deal Desk Agent",
                Topic = "pricing",
                AccessLevel = "internal",
                CurrentInstructions = "Sales representatives may approve standard enterprise discounts up to 20% without executive sign-off."
            }
        ], ct);
    }
    
}