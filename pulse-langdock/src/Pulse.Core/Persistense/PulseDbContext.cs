// Pulse.Core/Persistence/PulseDbContext.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Pulse.Contracts.Models;

namespace Pulse.Core.Persistence;

public sealed class TokenCounterState
{
    public int Id { get; set; } = 1;
    public int TotalTokensUsed { get; set; }
    public int TotalNaiveTokensBaseline { get; set; }
}

public sealed class PulseDbContext(DbContextOptions<PulseDbContext> options) : DbContext(options)
{
    public DbSet<AgentRecord> Agents => Set<AgentRecord>();
    public DbSet<ContextItem> ContextItems => Set<ContextItem>();
    public DbSet<ConflictCard> Conflicts => Set<ConflictCard>();
    public DbSet<AuditLogEntry> AuditLogs => Set<AuditLogEntry>();
    public DbSet<TokenCounterState> TokenCounters => Set<TokenCounterState>();

    public DbSet<ScenarioTemplate> ScenarioTemplates => Set<ScenarioTemplate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var dateTimeOffsetConverter = new ValueConverter<DateTimeOffset, long>(
            v => v.UtcTicks,
            v => new DateTimeOffset(v, TimeSpan.Zero));

        modelBuilder.Entity<AgentRecord>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Topic);
        });

        modelBuilder.Entity<ScenarioTemplate>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<ContextItem>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.ContentHash).IsUnique();
            entity.Property(x => x.CreatedAtUtc).HasConversion(dateTimeOffsetConverter);
        });

        modelBuilder.Entity<ConflictCard>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.CreatedAtUtc).HasConversion(dateTimeOffsetConverter);
        });

        modelBuilder.Entity<AuditLogEntry>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TimestampUtc).HasConversion(dateTimeOffsetConverter);
        });

        modelBuilder.Entity<TokenCounterState>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasData(new TokenCounterState
            {
                Id = 1,
                TotalTokensUsed = 0,
                TotalNaiveTokensBaseline = 0
            });
        });
    }
}